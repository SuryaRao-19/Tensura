# Tensura · Surya Rao / LucidForge Studios

Repository SuryaRao-19/Tensura, branch **work**. Latest remote SHA is the first field of `git ls-remote origin refs/heads/work`.

Completed & verified on Windows Godot `4.7.2.stable.official.ed1daf0bf` / GUT `9.7.1`:
- **M10** (`af307e4`): Side quests & exploration, including optional noncanon rare challengers (`135/135` tests, `5,444` asserts).
- **M11** (`2f9d02b`): Presentation & accessibility — independent Music/SFX/UI bus sliders, 8 procedural offline looping themes with 1s crossfade, Sage chime, CRT scanline overlay (off by default), screen shake, reduced flashes, high-contrast tags, text speed, Tab dialogue history (`141/141` tests, `5,546` asserts).
- **M12**: Endgame & polish — `EndgameBook`, Boss Rush, Survival, modifiers, Secret Echo, 10 achievements (3 hidden), completion %, `endgame_arena.tscn`, and post-credits `developer_room.tscn` completing all 24 maps (`144/144` tests across 13 scripts, `5,615` asserts, `combat-30`/`combat-60` `17/17`).
- **M14**: Future multiplayer architecture spec only (`docs/m14/README.md`, zero networking in v1).

Remaining (**M13** — [docs/m13/README.md](m13/README.md)):
- Fetch export templates (`python tools/prepare.py --fetch --templates`), update `tools/ci.py` for M10–M12 modules, and run `python tools/ci.py --export`.
- Hardware Windows x64 smoke test, physical controller checks, audio listening & visual screenshots, timed playthroughs, M05 art approvals, canon verification, and franchise/asset rights clearance.
