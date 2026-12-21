"""Offline checks for the reviewed V3 planning snapshot, not game tests."""
import csv
import hashlib
import json
import re
import unittest
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
KIT = HERE.parents[1] / "spec/v3"
DATA = KIT / "data"


def rows(path):
    with path.open(encoding="utf-8", newline="") as stream:
        return list(csv.DictReader(stream))


def load(name):
    return json.loads((DATA / (name + ".json")).read_text(encoding="utf-8"))


chapters = load("chapters")
world = load("world")
maps = {m["id"]: m for m in world["maps"]}
characters = load("characters")
skills = load("skills")
assets = rows(DATA / "asset_registry.csv")
features = rows(DATA / "feature_backlog.csv")
manifest = rows(HERE / "kit.csv")


class Planning(unittest.TestCase):
    def test_kit_and_prompts(self):
        self.assertEqual(len(manifest), 45)
        for row in manifest:
            # Keep the original V3 prefix, allowing the milestone checkboxes to advance.
            content = (KIT / row["path"]).read_bytes()
            if row["path"] in {"TASKS.md", "CHANGELOG.md", "docs/13_Risks_Decisions.md",
                               "data/asset_registry.csv"}:
                content = content[:int(row["bytes"])]
            if row["path"] == "TASKS.md":
                content = content.replace(b"- [x] M", b"- [ ] M")
            self.assertEqual(hashlib.sha256(content).hexdigest(), row["sha256"], row["path"])
        for n in range(15):
            title = f"M{n:02}"
            self.assertTrue((KIT / f"prompts/{title}.md").read_text().startswith("# " + title))

    def test_chapter_order(self):
        self.assertEqual([c["id"] for c in chapters],
                         ["prologue", *[f"c{i}" for i in range(1, 8)], "epilogue"])
        self.assertEqual(sum(c["minutes"] for c in chapters), 180)
        for c in chapters:
            self.assertEqual(maps[c["entry_map"]]["chapter"], c["id"])
            self.assertIn(c["beats"], (KIT / "docs/03_Narrative.md").read_text())

    def test_map_contract(self):
        self.assertEqual(world["tile_size"], 16)
        self.assertEqual(len(maps), len(world["maps"]))
        self.assertEqual(len(maps), 24)
        self.assertEqual(len(world["edges"]), 28)
        for key, m in maps.items():
            self.assertEqual(m["scene"], f"res://world/maps/{key}.tscn")
            self.assertEqual(m["spawn"], "entry")
            self.assertEqual(m["layers"], ["ground", "decoration", "collision", "above",
                                           "lighting", "triggers"])
            self.assertIn(f"**{key}** ({m['width_tiles']}×{m['height_tiles']} tiles)",
                          (KIT / "docs/05_World.md").read_text())

    def test_progressive_reachability(self):
        # Model destination chapter gates only. This cannot prove walkable scene geometry.
        arcs = set()
        for e in world["edges"]:
            a, b = e["a"], e["b"]
            self.assertTrue({a, b} <= maps.keys())
            self.assertNotIn((a, b), arcs)
            arcs.add((a, b))
            if e["bidirectional"]:
                arcs.add((b, a))
        self.assertNotIn(("cave_entry", "modern_world"), arcs)
        unlocked = set()
        for c in chapters:
            unlocked.add(c["id"])
            allowed = {k for k, m in maps.items() if m["chapter"] in unlocked}
            for start in ["modern_world", c["entry_map"]]:
                reached = {start}
                while new := {b for a, b in arcs if a in reached and b in allowed} - reached:
                    reached.update(new)
                self.assertEqual(reached, allowed if start == "modern_world"
                                 else allowed - {"modern_world"})

    def test_asset_coverage(self):
        self.assertEqual(len(characters), 21)
        expected = set(maps)
        for actor in characters:
            self.assertIn(actor["first_chapter"], {c["id"] for c in chapters})
            expected.update(actor["id"] + "_" + kind for kind in
                            ("sprite_sheet", "portrait", "reference_sheet"))
        self.assertEqual(len(expected), 87)
        self.assertEqual(Counter(a["id"] for a in assets if a["status"] == "missing"),
                         Counter(expected))
        self.assertEqual({a["source"] for a in assets if a["status"] == "reference only"},
                         {r["path"] for r in manifest if r["path"].endswith(".png")})
        self.assertEqual(len({a["id"] for a in assets}), len(assets))
        self.assertEqual(len(assets[:90]), 90)
        self.assertEqual({a["id"] for a in assets[90:]},
                         {"m01_cave_vista", "m01_motes", "m01_title_lettering",
                          "m02_cave_entry", "m02_cave_pool", "m02_cave_depths",
                          "m02_veldora_chamber", "m02_slime", "m02_markers",
                          "m03_serpent_pit", "m03_foes", "m03_strikes", "m03_cues",
                          "m04_runes", "m04_sage",
                          "m05_turns_r01", "m05_equipment_r01", "m05_portraits_r01",
                          "m05_masks_r01", "m05_gallery_r01",
                          "m06_station", "m06_platform", "m06_dialogue", "m06_landmarks", "m06_dawn", "m06_duet",
                          "m07_field", "m07_layers", "m07_bonds", "m07_support",
                          "m08_village", "m08_ledger", "m08_lanterns", "m08_stories",
                          "m09_routes", "m09_forces", "m09_dialogue", "m09_signs",
                      "m10_board", "m10_tasks", "m10_landmarks", "m10_rares",
                      "m11_audio", "m11_crt", "m11_settings", "m11_dialogue",
                      "m12_endgame", "m12_arena", "m12_sanctuary",
                      "hd2d_shaders", "hd2d_textures", "hd2d_sanctuary", "hd2d_transition",
                      "rpg3d_blender", "rpg3d_shaders", "rpg3d_world",
                      "rpg3d_characters", "rpg3d_world_assets", "rpg3d_textures",
                      "rpg3d_sky_shader", "rpg3d_cc0_sources",
                      "anime_portraits_rimuru", "anime_portraits_slime",
                      "anime_portraits_shuna", "anime_portraits_benimaru",
                      "anime_portraits_ranga", "anime_portraits_veldora",
                      "anime_portraits_shizu", "anime_portraits_gobta",
                      "anime_portraits_ifrit", "anime_portraits_sage",
                      "anime_portraits_rigurd", "anime_portraits_shion",
                      "anime_portraits_souei",
                      "campaign_stage",
                      "rpg_shrine",
                      "rpg_combat",
                      "rpg_progression", "rpg_core_tests"})
        for asset in assets[90:]:
            self.assertEqual(asset["status"], "private prototype")
            self.assertTrue((HERE.parents[1] / asset["source"]).is_file())
        self.assertTrue(all(a["approval"] == "pending" for a in assets))

    def test_skill_seed(self):
        self.assertEqual(Counter(s["kind"] for s in skills), {"active": 28, "unique": 2})
        self.assertEqual(len({s["id"] for s in skills}), 30)
        for s in skills:
            self.assertEqual(s["effect_id"], s["id"])
            self.assertIn(s["unlock_chapter"], {c["id"] for c in chapters})
            self.assertTrue(0 <= s["mp"] <= 12 and s["cooldown_seconds"] > 0)

    def test_feature_retention(self):
        counts = [29, 25, 25, 20, 20, 15, 25, 20, 20, 25, 15, 25, 15, 25]
        self.assertEqual([f["id"] for f in features],
                         [f"{i:02}-{j:02}" for i, n in enumerate(counts, 1)
                          for j in range(1, n + 1)])
        self.assertEqual(Counter(f["priority"] for f in features), {"P0": 65, "P1": 145, "P2": 94})
        self.assertTrue(all(f["status"] == "planned" and f["acceptance"] for f in features))

    def test_link_coverage_and_pins(self):
        links = rows(HERE / "links.csv")
        urls = set()
        for r in manifest:
            if not r["path"].endswith(".png"):
                urls.update(re.findall(r'https?://[^" )\n]+', (KIT / r["path"]).read_text()))
        self.assertEqual({x["url"] for x in links}, urls)
        self.assertEqual(len(urls), 42)
        deps = load("dependencies")
        self.assertEqual(len(deps), 19)
        pins = json.loads((HERE / "candidates.lock.json").read_text())
        self.assertEqual(len({p["upstream"] for p in pins}), 14)
        for d in deps:
            self.assertFalse(d["approved"])
            if d["url"].startswith("https://github.com/") and d["url"].count("/") == 4:
                self.assertIn(d["url"], {p["upstream"] for p in pins})
        for p in pins:
            self.assertRegex(p["commit"], "^[0-9a-f]{40}$")
            self.assertFalse(p["approved"])
            if p["license"] != "unresolved":
                self.assertRegex(p["license_sha256"], "^[0-9a-f]{64}$")


if __name__ == "__main__":
    unittest.main(verbosity=2)
