"""Offline, clean-room M09 gate. Requires the pinned Godot binary and prepared archive cache."""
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
    result = subprocess.run(command, cwd=cwd, env=env, timeout=180, stdout=subprocess.PIPE,
                            stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
    log = re.sub(r"\x1b\[[0-9;]*m", "", result.stdout)
    (LOGS / (label + ".log")).write_text(log)
    clean = not re.search(r"ERROR:|WARNING:|\d+ Orphans|crashed with signal", log)
    ok = result.returncode == 0
    if expected_failure:
        ok = result.returncode != 0 and "M09_SENTINEL" in log and re.search(r"Failing Tests\s+1\b", log)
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
        config.write_text("\n".join(line for line in config.read_text().splitlines()
                                    if "res://tests/" not in line) + "\n")
    prepare(work, release=release)
    return work


def pipeline(tmp, export):
    home = tmp / "profile"
    home.mkdir()
    env = dict(os.environ, HOME=str(home), XDG_DATA_HOME=str(home / "data"),
               XDG_CONFIG_HOME=str(home / "config"), XDG_CACHE_HOME=str(home / "cache"))
    engine = os.environ.get("GODOT", "godot")
    pin = LOCK["godot"]
    version = run("version", [engine, "--headless", "--version"], env=env, cwd=tmp).strip()
    check(version == pin["tag"].replace("-", ".") + ".official." + pin["commit"][:9], version)
    print(version)
    for name, path in [("kit", "spec/v3/tools/validate.py"), ("planning", "docs/m00/check.py")]:
        run(name, [sys.executable, path], env=env, cwd=ROOT)
    for label, path in [("art-build", "tools/art/build.py"), ("art-pack", "tools/art/pack.py")]:
        print(run(label, [sys.executable, path, "--check"], env=env, cwd=ROOT).strip())
    notices = (ROOT / "game/assets/notices.txt").read_bytes()
    godot_text, dialogue_text = notices.split(b"\nDialogue Manager 4.3.0\n")
    for name, body in [("godot", godot_text.split(b"\n", 1)[1]), ("dialogue_manager", dialogue_text)]:
        check(hashlib.sha256(body).hexdigest() == LOCK[name]["license_sha256"], f"{name} notice drift")
    game = project(tmp, release=False)

    gut_license = game / "addons/gut/LICENSE.md"
    check(hashlib.sha256(gut_license.read_bytes()).hexdigest() == LOCK["gut"]["license_sha256"],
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
             "journey/journey")
    for scene in story:
        godot(scene.split("/")[-1]+"-boot", f"res://{scene}.tscn", "--quit-after", "8")
    gut = ("-s", "addons/gut/gut_cmdln.gd", "-gexit")
    suite = godot("tests", *gut, "-gdir=res://tests", "-ginclude_subdirs")
    total = re.search(r"^Tests\s+(\d+)$", suite, re.M)
    passed = re.search(r"^Passing Tests\s+(\d+)$", suite, re.M)
    check(total and passed and int(total[1]) >= 120 and total[1] == passed[1],
          "Incomplete test run")
    check("res://tests/test_skills.gd" in suite and "test_trial_finisher_requires_three_unique_hits" in suite,
          "Missing M04 skills suite")
    check("res://tests/test_art.gd" in suite and "test_finish_is_isolated" in suite,
          "Missing M05 character pipeline suite")
    print(suite[suite.rindex("Totals"):].strip())
    check("res://tests/test_chapter.gd" in suite and "test_pact_exit_recap_without_optional_rewards" in suite,
          "Missing M06 campaign suite")
    check("res://tests/test_party.gd" in suite and
          "test_linked_support_has_one_clock_and_no_player_hitstop" in suite, "Missing M07 party suite")
    check("res://tests/test_village.gd" in suite and
          "test_fixed_prices_and_no_crafting_arbitrage" in suite and
          "test_hub_paths_and_campaign_isolation" in suite, "Missing M08 settlement suite")
    check("res://tests/test_journey.gd" in suite and
          "test_play_campaign_skip_choices_predator_and_credits" in suite and
          "test_five_defeats_reload_exact_checkpoint" in suite, "Missing M09 campaign suite")
    for fps in ("30", "60"):
        replay = godot(f"combat-{fps}", "--max-fps", fps, *gut, "-gtest=res://tests/test_combat.gd")
        check(re.search(r"^Passing Tests\s+17$", replay, re.M), f"Combat replay incomplete at {fps}")
    sentinel = game / "negative.gd"
    sentinel.write_text('extends GutTest\nfunc test_failure():\n\tassert_true(false, "M09_SENTINEL")\n')
    godot("runner-negative-control", *gut, "-gtest=res://negative.gd", fail=True)
    if not export:
        return

    game = project(tmp, release=True)
    templates = home / "data/godot/export_templates" / pin["tag"].replace("-", ".")
    templates.mkdir(parents=True)
    name = "windows_release_x86_64.exe"
    with archive("godot", False) as z, z.open("templates/" + name) as source:
        with (templates / name).open("wb") as target:
            shutil.copyfileobj(source, target)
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
                "world/exploration.tscn.remap", "world/trial.tscn.remap"]
    required.extend(f"skills/{module}.gdc" for module in
                    ("sage", "skill_art", "skill_input", "skill_book", "skill_runner"))
    required.extend(["ui/sage_panel.gdc", "inventory/goods.gdc"])
    required.extend(f"settlement/{module}.gdc" for module in
                    ("hub", "village", "village_plan", "village_save", "village_art", "village_ledger"))
    required.extend(f"journey/{module}.gdc" for module in
                    ("road", "road_art", "trail", "journey", "adversary", "chronicle", "voices"))
    required.extend(f"world/maps/{name}.tscn.remap" for name in
                    ("jura_path", "wolf_glade", "trade_road", "dwargon_gate", "dwargon_market",
                     "smithy", "forest_camp", "ifrit_arena", "ogre_ruins", "training_ground",
                     "marsh_gate", "lizard_camp", "marsh_crossing", "battlefield", "orc_arena", "council"))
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
        godot("packed-"+scene.split("/")[-1], "--main-pack", str(pck), f"res://{scene}.tscn", "--quit-after", "8")
    for file in [exe, pck]:
        with file.open("rb") as stream:
            print(hashlib.file_digest(stream, "sha256").hexdigest(), file.name)
        shutil.copy2(file, LOGS.parent / file.name)
    notices_file = LOGS.parent / "NOTICES.txt"
    shutil.copy2(ROOT / "game/assets/notices.txt", notices_file)
    with zipfile.ZipFile(LOGS.parent / "TempestOrigins-M09-Windows.zip", "w", zipfile.ZIP_DEFLATED) as z:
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
    print("M09 gate passed")
