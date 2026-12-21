"""Recreate generated inputs from the approved archives. Network access is opt-in."""
import argparse
import hashlib
import json
import shutil
import tempfile
import urllib.request
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LOCK = json.loads((ROOT / "dependencies.lock.json").read_text())
CACHE = ROOT / ".cache"


def archive(name, fetch):
    pin = LOCK[name]
    path = CACHE / ("templates.tpz" if name == "godot" else name + ".zip")
    if fetch and not path.exists():
        CACHE.mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(dir=CACHE) as tmp:
            pending = Path(tmp) / "download"
            with urllib.request.urlopen(pin["archive"], timeout=120) as src, pending.open("wb") as out:
                shutil.copyfileobj(src, out)
            verify(pending, pin["sha256"])
            pending.replace(path)
    if not path.exists():
        raise SystemExit(f"Missing {path}. Populate the cache or use --fetch.")
    verify(path, pin["sha256"])
    return zipfile.ZipFile(path)


def verify(path, digest):
    with path.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != digest:
            raise SystemExit(f"SHA-256 mismatch for {path}")


def addon(game, name, fetch):
    with archive(name, fetch) as z:
        if z.comment.decode() != LOCK[name]["commit"]:
            raise SystemExit(f"Unexpected revision for {name}")
        for member in z.namelist():
            relative = member.partition("/")[2]
            if member.endswith("/") or not relative.startswith(f"addons/{name}/"):
                continue
            target = game / relative
            if not target.resolve().is_relative_to(game.resolve()):
                raise ValueError(relative)
            data = z.read(member)
            if relative.endswith("components/update_button.gd"):
                # Do not contact GitHub from the editor, even on a fresh user profile.
                guard = b'if DMSettings.get_user_value("check_for_updates", true):'
                if data.count(guard) != 1:
                    raise ValueError("Review editor update check")
                data = data.replace(guard, b'if false: # Offline project')
            target.parent.mkdir(parents=True, exist_ok=True)
            if not target.exists() or target.read_bytes() != data:
                target.write_bytes(data)


def prepare(game, fetch=False, release=False):
    addon(game, "dialogue_manager", fetch)
    if not release:
        addon(game, "gut", fetch)
    data = ROOT / "spec/v3/data"
    catalog = {key: json.loads((data / (key + ".json")).read_text(encoding="utf-8"))
               for key in ("chapters", "skills", "world", "characters", "quests")}
    # Keep reference URLs and unapproved art directions out of runtime data.
    catalog["characters"] = [{k: row[k] for k in ("id", "name", "first_chapter")}
                             for row in catalog["characters"]]
    (game / "data/catalog.json").write_text(json.dumps(catalog, indent=2) + "\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--fetch", action="store_true", help="Fetch missing pinned add-ons")
    parser.add_argument("--templates", action="store_true", help="Also cache Windows export templates")
    args = parser.parse_args()
    prepare(ROOT / "game", args.fetch)
    if args.templates:
        archive("godot", args.fetch).close()
