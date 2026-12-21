"""Offline, clean-room M13 gate. Requires the pinned Godot binary and prepared archive cache."""
import argparse
import hashlib
import os
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

from prepare import LOCK, ROOT, archive, prepare


def check(condition, message):
    if not condition:
        raise SystemExit(message)


def run(label, command, *, env, cwd, expected_failure=False):
    print(f"== {label} ==", flush=True)
    result = subprocess.run(command, cwd=cwd, env=env, timeout=240, stdout=subprocess.PIPE,
                            stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
    log = re.sub(r"\x1b\[[0-9;]*m", "", result.stdout)
    (LOGS / (label + ".log")).write_text(log, encoding="utf-8")
    clean = not re.search(r"ERROR:|WARNING:|\d+ Orphans|ObjectDB instances leaked|resources still in use|crashed with signal", log)
    ok = result.returncode == 0
    if expected_failure:
        ok = result.returncode != 0 and "M13_SENTINEL" in log and re.search(r"Failing Tests\s+1\b", log)
    if not ok or not clean:
        print(log[-3500:])
        raise SystemExit(f"Check {label} failed. See {LOGS / (label + '.log')}")
    print(f"exit {result.returncode}" + (" (expected failure)" if expected_failure else ""))
    return log


def project(tmp, release):
    work = tmp / ("release" if release else "development")
    excluded = [".godot", "addons", "catalog.json"]
    if release:
        excluded.append("tests")
    shutil.copytree(ROOT / "game", work, ignore=shutil.ignore_patterns(*excluded))
    if release:
        config = work / "project.godot"
        config.write_text("\n".join(line for line in config.read_text(encoding="utf-8").splitlines()
                                    if "res://tests/" not in line) + "\n", encoding="utf-8")
    prepare(work, release=release)
    return work


def default_engine():
    env_godot = os.environ.get("GODOT")
    if env_godot:
        return env_godot
    win_bin = ROOT / ".cache/bin/Godot_v4.7.2-stable_win64_console.exe"
    if os.name == "nt" and win_bin.exists():
        return str(win_bin)
    return "godot"


def pipeline(tmp, export):
    home = tmp / "profile"
    home.mkdir()
    appdata = home / "appdata"
    local_appdata = home / "localappdata"
    appdata.mkdir()
    local_appdata.mkdir()
    env = dict(os.environ, HOME=str(home), APPDATA=str(appdata), LOCALAPPDATA=str(local_appdata),
               XDG_DATA_HOME=str(home / "data"), XDG_CONFIG_HOME=str(home / "config"),
               XDG_CACHE_HOME=str(home / "cache"))
    engine = default_engine()
    pin = LOCK["godot"]
    version = run("version", [engine, "--headless", "--version"], env=env, cwd=tmp).strip()
    check(version == pin["tag"].replace("-", ".") + ".official." + pin["commit"][:9], version)
    print(version)
    for name, path in [("kit", "spec/v3/tools/validate.py"), ("planning", "docs/m00/check.py")]:
        run(name, [sys.executable, path], env=env, cwd=ROOT)
    for label, path in [("art-build", "tools/art/build.py"), ("art-pack", "tools/art/pack.py")]:
        print(run(label, [sys.executable, path, "--check"], env=env, cwd=ROOT).strip())
    notices = (ROOT / "game/assets/notices.txt").read_bytes().replace(b"\r\n", b"\n")
    godot_text, dialogue_text = notices.split(b"\nDialogue Manager 4.3.0\n")
    for name, body in [("godot", godot_text.split(b"\n", 1)[1]), ("dialogue_manager", dialogue_text)]:
        check(hashlib.sha256(body).hexdigest() == LOCK[name]["license_sha256"], f"{name} notice drift")
    game = project(tmp, release=False)

    gut_license = game / "addons/gut/LICENSE.md"
    check(hashlib.sha256(gut_license.read_bytes().replace(b"\r\n", b"\n")).hexdigest() == LOCK["gut"]["license_sha256"],
          "GUT license drift")

    def godot(label, *args, fail=False):
        return run(label, [engine, "--headless", *args], env=env, cwd=game, expected_failure=fail)

    godot("first-import", "--import")
    godot("second-import", "--import")
    godot("boot", "--quit-after", "8")
    godot("cave-boot", "res://world/exploration.tscn", "--quit-after", "8")
    godot("trial-boot", "res://world/trial.tscn", "--quit-after", "8")
    godot("gallery-boot", "res://art/gallery.tscn", "--quit-after", "8")
    story = ("world/maps/modern_world", "chapter/campaign", "party/party_run", "world/maps/goblin_village",
             "journey/journey", "endgame/endgame_arena", "hd2d/hd2d_cave", "rpg3d/world3d")
    for scene in story:
        godot(scene.split("/")[-1] + "-boot", f"res://{scene}.tscn", "--quit-after", "8")
    gut = ("-s", "addons/gut/gut_cmdln.gd", "-gexit")
    suite = godot("tests", *gut, "-gdir=res://tests", "-ginclude_subdirs")
    total = re.search(r"^Tests\s+(\d+)$", suite, re.M)
    passed = re.search(r"^Passing Tests\s+(\d+)$", suite, re.M)
    check(total and passed and int(total[1]) >= 170 and total[1] == passed[1],
          "Incomplete test run")
    scripts = re.search(r"^Scripts\s+(\d+)$", suite, re.M)
    assertions = re.search(r"^Asserts\s+(\d+)$", suite, re.M)
    check(scripts and int(scripts[1]) >= 16 and assertions and int(assertions[1]) >= 5990,
          "Incomplete suite or assertions missing")
    for needle in [
        "res://tests/test_rpg_core.gd", "test_legacy_slot_migration_and_malformed_rpg",
        "test_fifth_slot_and_elemental_reactions", "test_shrine_commit_refill_respawn_and_travel",
        "test_unified_campaign_stage_and_title_routes", "test_exhibition_uses_postcredits_build_without_mutating_slot",
        "res://tests/test_skills.gd", "test_trial_finisher_requires_three_unique_hits",
        "res://tests/test_art.gd", "test_finish_is_isolated",
        "res://tests/test_chapter.gd", "test_pact_exit_recap_without_optional_rewards",
        "res://tests/test_party.gd", "test_linked_support_has_one_clock_and_no_player_hitstop",
        "res://tests/test_village.gd", "test_fixed_prices_and_no_crafting_arbitrage",
        "test_hub_paths_and_campaign_isolation",
        "res://tests/test_journey.gd", "test_play_campaign_skip_choices_predator_and_credits",
        "test_five_defeats_reload_exact_checkpoint",
        "res://tests/test_quests.gd", "test_rare_encounter_escape_reward_and_rollback",
        "res://tests/test_presentation.gd", "test_music_themes_crossfade_and_map_routing",
        "res://tests/test_endgame.gd", "test_developer_room_locked_before_credits_and_open_after",
        "res://tests/test_hd2d.gd", "test_hd2d_sanctuary_scene_structure_and_actions",
        "test_anime_portraits_load_for_dialogue_cast",
        "res://tests/test_3d.gd", "test_rigged_characters_have_skeletal_animations",
        "test_world3d_realms_forms_npcs_and_boss_weakness",
    ]:
        check(needle in suite, f"Missing suite check: {needle}")
    print(suite[suite.rindex("Totals"):].strip())
    for fps in ("30", "60"):
        replay = godot(f"combat-{fps}", "--max-fps", fps, *gut, "-gtest=res://tests/test_combat.gd")
        check(re.search(r"^Passing Tests\s+20$", replay, re.M), f"Combat replay incomplete at {fps}")
    sentinel = game / "negative.gd"
    sentinel.write_text('extends GutTest\nfunc test_failure():\n\tassert_true(false, "M13_SENTINEL")\n', encoding="utf-8")
    godot("runner-negative-control", *gut, "-gtest=res://negative.gd", fail=True)
    if not export:
        return

    game = project(tmp, release=True)
    tag_dir = pin["tag"].replace("-", ".")
    template_roots = [home / "data/godot/export_templates" / tag_dir,
                      appdata / "Godot/export_templates" / tag_dir]
    name = "windows_release_x86_64.exe"
    with archive("godot", False) as z, z.open("templates/" + name) as source:
        payload = source.read()
    for templates in template_roots:
        templates.mkdir(parents=True, exist_ok=True)
        (templates / name).write_bytes(payload)
    godot("release-import", "--import")
    output = tmp / "output"
    output.mkdir()
    exe = output / "TempestOrigins.exe"
    pck = exe.with_suffix(".pck")
    log = godot("windows-export", "--export-release", "Windows Desktop", str(exe))
    packed = [line for line in log.splitlines() if "Storing File:" in line]
    check(packed and not any("addons/gut/" in line or "res://tests/" in line or
                             "branch.dialogue" in line for line in packed), "Test content in build")
    required = ["data/catalog.json", "assets/notices.txt", "ui/title.tscn.remap",
                "ui/crt_overlay.gdc", "ui/screen_transition.gdc", "audio/audio_service.gdc",
                "hd2d/hd2d_textures.gdc", "hd2d/hd2d_sprite.gdc", "hd2d/hd2d_cave.gdc",
                "assets/hd2d_cast/manifest.json",
                "assets/anime_portraits/rimuru_human.png.import", "assets/anime_portraits/rimuru_slime.png.import",
                "assets/anime_portraits/shuna.png.import", "assets/anime_portraits/benimaru.png.import",
                "assets/anime_portraits/ranga.png.import", "assets/anime_portraits/veldora.png.import",
                "assets/anime_portraits/shizu.png.import", "assets/anime_portraits/gobta.png.import",
                "assets/anime_portraits/ifrit.png.import", "assets/anime_portraits/great_sage.png.import",
                "assets/anime_portraits/rigurd.png.import", "assets/anime_portraits/shion.png.import",
                "assets/anime_portraits/souei.png.import",
                "shaders/water_hd2d.gdshader", "shaders/magic_ring.gdshader", "shaders/transition.gdshader",
                "shaders/slash_arc.gdshader",
                "shaders/toon_cel.gdshader", "shaders/slime_3d.gdshader", "shaders/ink_outline.gdshader",
                "shaders/anime_sky.gdshader", "shaders/anime_grass.gdshader", "shaders/lava_flow.gdshader",
                "rpg3d/world3d.gdc",
                "assets/models3d/rimuru_human_3d.glb.import", "assets/models3d/rimuru_slime_3d.glb.import",
                "assets/models3d/ifrit_3d.glb.import", "assets/models3d/direwolf_3d.glb.import",
                "assets/models3d/shuna_3d.glb.import", "assets/models3d/benimaru_3d.glb.import",
                "assets/models3d/gobta_3d.glb.import",
                "assets/models3d/anime_tree.glb.import", "assets/models3d/tempest_house.glb.import",
                "assets/models3d/tempest_shrine_hall.glb.import", "assets/models3d/stone_bridge.glb.import",
                "assets/models3d/lantern_post.glb.import", "assets/models3d/mountain_ridge.glb.import",
                "assets/models3d/magma_pillar.glb.import", "assets/models3d/bush_flower.glb.import",
                "assets/models3d/rune_arch.glb.import", "assets/models3d/tempest_gate.glb.import",
                "assets/textures3d/anime_grass.png.import", "assets/textures3d/anime_cobble.png.import",
                "assets/textures3d/face_rimuru.png.import", "assets/textures3d/magma_basalt.png.import",
                "world/exploration.tscn.remap", "world/trial.tscn.remap"]
    required.extend(f"skills/{module}.gdc" for module in
                    ("sage", "skill_art", "skill_input", "skill_book", "skill_runner"))
    required.extend(f"rpg/{name}.gdc" for name in ("player_progression", "combat_flow", "rest_shrine"))
    required.append("hd2d/campaign_stage.gdc")
    required.extend(["ui/sage_panel.gdc", "inventory/goods.gdc"])
    required.extend(f"settlement/{module}.gdc" for module in
                    ("hub", "village", "village_plan", "village_save", "village_art", "village_ledger"))
    required.extend(f"journey/{module}.gdc" for module in
                    ("road", "road_art", "trail", "journey", "adversary", "chronicle", "voices"))
    required.extend(f"quests/{module}.gdc" for module in
                    ("requests", "board", "field_tasks", "landmarks", "rare_foes"))
    required.extend(f"endgame/{module}.gdc" for module in ("endgame_book", "endgame_arena"))
    required.extend(f"world/maps/{name}.tscn.remap" for name in
                    ("jura_path", "wolf_glade", "trade_road", "dwargon_gate", "dwargon_market",
                     "smithy", "forest_camp", "ifrit_arena", "ogre_ruins", "training_ground",
                     "marsh_gate", "lizard_camp", "marsh_crossing", "battlefield", "orc_arena",
                     "council", "secret_grove", "developer_room"))
    required.extend(f"party/{module}.gdc" for module in
                    ("party_book", "party_art", "party_panel", "partner", "party_run"))
    required.extend(["data/art_studies.json", "art/gallery.tscn.remap"])
    required.extend(f"assets/studies/{name}.png.import" for name in
                    ("turns", "equipment", "portraits", "masks"))
    for name in ("cave_entry", "cave_pool", "cave_depths", "veldora_chamber", "serpent_pit"):
        required.extend([f"world/maps/{name}.tscn.remap", f"assets/cavern/{name}.png.import"])
    required.extend(f"{scene}.tscn.remap" for scene in story)
    required.extend(f"chapter/{script}.gdc" for script in
                    ("campaign", "second_life", "story_panel", "chapter_record", "landmarks", "platform", "daylight", "echo_duet"))
    for path in required:
        check(any(path in line for line in packed), f"Missing {path}")
    with exe.open("rb") as f:
        check(f.read(2) == b"MZ", "Missing executable")
        f.seek(60)
        f.seek(int.from_bytes(f.read(4), "little"))
        check(f.read(6) == b"PE\0\0\x64\x86", "Expected Windows x64")
    check(pck.read_bytes().startswith(b"GDPC"), "Invalid package")
    godot("packed-boot", "--main-pack", str(pck), "--quit-after", "8")
    godot("packed-trial", "--main-pack", str(pck), "res://world/trial.tscn", "--quit-after", "8")
    godot("packed-gallery", "--main-pack", str(pck), "res://art/gallery.tscn", "--quit-after", "8")
    for scene in story:
        godot("packed-" + scene.split("/")[-1], "--main-pack", str(pck), f"res://{scene}.tscn", "--quit-after", "8")
    for file in [exe, pck]:
        with file.open("rb") as stream:
            print(hashlib.file_digest(stream, "sha256").hexdigest(), file.name)
        shutil.copy2(file, LOGS.parent / file.name)
    notices_file = LOGS.parent / "NOTICES.txt"
    shutil.copy2(ROOT / "game/assets/notices.txt", notices_file)
    with zipfile.ZipFile(LOGS.parent / "TempestOrigins-M13-Windows.zip", "w", zipfile.ZIP_DEFLATED) as z:
        for item in [exe, pck, notices_file]:
            z.write(item, item.name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--export", action="store_true", help="also test and stage Windows x64")
    args = parser.parse_args()
    LOGS = ROOT / "builds/logs"
    LOGS.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="tempest-ci-") as folder:
        pipeline(Path(folder), args.export)
    print("M13 gate passed")
