# M13 · QA and Windows export checklist

**Surya Rao · LucidForge Studios**

Status: **Awaiting export templates & hardware QA**. Automated headless verification covers all 13 test suites (foundation, traversal, combat at 30/60 FPS, skills, art, chapter 1, party, settlement, campaign, quests/exploration, presentation/accessibility, endgame).

## Export setup

To produce a clean Windows x64 release package on this machine:

1. Download the locked export templates (`templates.tpz`, ~1.2 GiB, SHA-256 `f298490b8d44d934be425a5a65a51bf15f422428b229a06a6e11d9ffea248011` in `dependencies.lock.json`):
   ```sh
   python tools/prepare.py --fetch --templates
   ```
2. Run the clean-room CI + export script (`GODOT` set to `.cache/bin/Godot_v4.7.2-stable_win64_console.exe`):
   ```sh
   python tools/ci.py --export
   ```
   *(Update `tools/ci.py` expected test count / required paths for M10–M12 modules before running.)*

## Hardware & release checklist (remaining before public distribution)

- [ ] Extract and run `TempestOrigins.exe` + `.pck` + `NOTICES.txt` offline on target Windows x64 hardware.
- [ ] Verify audio output (Master, Music, SFX, UI sliders, 1s crossfade, Sage tone) and listening balance.
- [ ] Verify physical controller input, hotplug reconnection, remapped combat keys, and button hints.
- [ ] Verify fullscreen toggle, integer scaling, CRT filter (default off), high-contrast status tags, reduced flashes, screen shake toggle, text speed, and Tab dialogue history visually.
- [ ] Time three first-time players from New game through credits and optional side quests / Developer Sanctuary.
- [ ] Complete M05 character art review approvals (29 studies) and animation sign-off.
- [ ] Complete licensed canon verification across `docs/m06–m09/canon.csv`.
- [ ] Obtain franchise IP & third-party asset clearance before any public release/distribution.
