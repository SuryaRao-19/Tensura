# M13 · QA and Windows export

**Surya Rao · LucidForge Studios**

Private fan prototype (`0.13.0`). **Clean-room CI and Windows x64 export passed** with zero errors, zero warnings, zero orphans, and zero leaked ObjectDB instances.

## Verification summary

See [evidence.txt](evidence.txt) (`tools/ci.py --export`, Godot `4.7.2.stable.official.ed1daf0bf`, GUT `9.7.1`):

- `spec/v3/tools/validate.py` — passed (all 304 planned features retained)
- `docs/m00/check.py` — 8/8 OK
- `tools/art/build.py --check` & `tools/art/pack.py --check` — passed
- License SHA-256 checks — Godot, Dialogue Manager `4.3.0`, and GUT `9.7.1` exact matches (CRLF-normalized)
- Clean double headless import (`first-import`, `second-import`) — exit 0
- All 10 scenes booted cleanly in source and packed `.pck` (`title`, `cave`, `trial`, `gallery`, `modern_world`, `campaign`, `party_run`, `goblin_village`, `journey`, `endgame_arena`)
- Full GUT suite — **13 scripts, 144/144 passed, 5,615 asserts** (zero warnings/orphans)
- `combat-30` & `combat-60` — **17/17 each**
- Negative control sentinel (`M13_SENTINEL`) — failed as expected (`exit 1`)
- Fixed `AudioService` `Dummy` driver exit leak (2 ObjectDB instances guarded cleanly without affecting live audio)
- Native Windows executable smoke test (`TempestOrigins.exe --headless --quit-after 10`) — **ExitCode 0**

## Exported Windows x64 package (local `builds/`, gitignored)

- `TempestOrigins-M13-Windows.zip` — 37.98 MB (contains all three files below; extract together)
- `TempestOrigins.exe` — 109,268,480 bytes (`sha256: d34d36f3be1a6c49c56525ae86469b92e4f417ddf0b43cf00dd80c385c4b0562`)
- `TempestOrigins.pck` — (`sha256: c0818d8608b4f6f8be4abb804dc9c1a92c9b1bf43aaca1f29fb4c7586d6e937b`)
- Display: Maximized HiDPI (`allow_hidpi=true`, `canvas_items`, `aspect=keep`, `scale_mode=fractional`, `1920×1200` 16:10 base) matching `2560×1600` QHD+ displays cleanly while keeping pixel art nearest-neighbor.
- `NOTICES.txt` — 2,347 bytes

## Manual hardware & release sign-off (before any public distribution)

- [ ] Launch `TempestOrigins.exe` with graphics + live audio (Master, Music, SFX, UI sliders, 1s crossfade, Sage tone).
- [ ] Verify physical controller input, hotplug reconnection, remapped keys, and button hints.
- [ ] Visually review fullscreen, CRT filter (default off), high-contrast status tags, reduced flashes, screen shake toggle, text speed, and Tab dialogue history.
- [ ] Time first-time playthroughs from New game through credits, side quests, and Developer Sanctuary.
- [ ] Complete M05 character art review approvals (29 studies) and animation sign-off.
- [ ] Complete licensed canon verification across `docs/m06–m09/canon.csv`.
- [ ] Obtain franchise IP & third-party asset clearance before any public release/distribution.
