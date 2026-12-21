# M12 · Endgame and polish

**Surya Rao · LucidForge Studios**

Private fan prototype. All 304 planned features remain tracked.

## What M12 adds

- **Endgame ledger (`game/endgame/endgame_book.gd`)**: Pure, validated logic persisted separately at `user://endgame_record.json` (never modifies story slots or practice profiles):
  - **Boss Rush (`13-03`, `09-20`)**: Sequential 5-boss noncanon rematch gauntlet (`wolf`, `ifrit`, `duelist`, `general`, `disaster`) with run timer (`13-12`) and S/A/B/C rating (`13-11`).
  - **Survival & Challenge Dungeon (`13-04`, `13-05`)**: Deterministic escalating waves with a miniboss every 3rd wave.
  - **Optional Modifiers (`13-13`)**: `No heal`, `Brisk` (0.85× HP / 1.25× dmg), and `Tough` (1.35× HP / 1.15× dmg).
  - **Secret Noncanon Boss (`13-08`)**: `Astral Echo` (noncanon violet-tinted encounter, isolated from story flags).
  - **Achievements (`13-07`)**: 10 tracked milestones including 3 hidden entries whose descriptions stay masked until earned.
  - **Completion % (`13-09`)**: Summarizes story stops (22), memories (21), claimed requests (20), landmarks (17), rare foes (3), and achievements (10).
  - **NG+ Hook (`13-02`)**: Blueprint note preserved without altering story gates.
- **Playable noncanon arena (`game/endgame/endgame_arena.gd`, `.tscn`)**: Supports `boss_rush`, `survival`, and `secret` modes. Exposed via `Practice → Boss rush` (separate from story saves).
- **Developer Sanctuary (`game/world/maps/developer_room.tscn`)**: Completes all 24 authored maps from `world.json`. Strictly locked before epilogue credits (`stop != "freedom"` and `credits_seen == false`); after credits, accessible from village travel with Surya Rao / LucidForge Studios credits, live completion breakdown, and achievements readout.

## Verification

See [evidence.txt](evidence.txt) (run on Windows with Godot `4.7.2.stable.official.ed1daf0bf` and GUT `9.7.1`, full suite across 13 scripts + 30/60 FPS combat checks).

## Deferred checks

- Manual graphical playtests of Boss Rush, Survival, Secret Echo, and Developer Sanctuary, balance tuning, screenshots, and Windows x64 release packaging belong to M13.
- Rollback point before M12: `2f9d02b` (M11).
