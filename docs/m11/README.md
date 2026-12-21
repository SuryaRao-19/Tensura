# M11 · Presentation and accessibility

**Surya Rao · LucidForge Studios**

Private fan prototype. All 304 planned features remain tracked. Zero external audio or paid dependencies added.

## What M11 adds

- **Independent Audio Mixer (`game/audio/audio_service.gd`, `title.gd`)**: Separate persisted `Music`, `SFX`, and `UI` bus sliders (`0–100%`) alongside `Master volume` (`11-14`). Master mute never clobbers channel levels and channel updates never overwrite master mute.
- **Original Procedural Regional Themes (`audio_service.gd`)**: Eight lightweight offline synthesized looping `AudioStreamWAV` themes (`title`, `cave`, `forest`, `village`, `dwargon`, `battle`, `boss`, `finale`) with 1.0s parallel crossfade (`11-01–05`) and map/combat/boss routing (`AudioService.theme_for_map`). No ripped anime audio or external files.
- **Great Sage Chime (`11-10`)**: Synthesized crystalline chime plays on the `UI` bus when `"Great Sage"` speaks.
- **Accessibility & Display Settings (`game/services/settings.gd`, `title.gd`)**: Backward-compatible with M01 `settings.cfg` files:
  - Screen shake toggle independent of reduced motion (`12-23`)
  - Reduced flashes toggle suppressing hit flash modulation (`12-24`)
  - High-contrast mode with stronger panel borders and color-independent status tags (`[PSN]`, `[WEB]`, `[SHD]`) (`12-25`)
  - Dialogue text speed (`Instant`, `Fast`, `Normal`), completing the current line on first Enter before advancing (`12-20`)
  - Dialogue history ring buffer (24 lines) toggled with **Tab** (`12-21`)
  - Optional pixel-safe CRT scanline overlay autoload (`game/ui/crt_overlay.gd`, **off by default**, ignores pointer input) (`10-19`)
  - Fullscreen toggle guarded for headless execution (`12-18`)

## Verification

See [evidence.txt](evidence.txt). Verified on Windows with Godot `4.7.2.stable.official.ed1daf0bf` and GUT `9.7.1`:

- Full GUT suite (`res://tests`, including `test_presentation.gd` 6/6 and `test_shell.gd` 3/3) — **12 scripts, 141/141 passed, 5,546 asserts**
- `test_combat.gd` at 30 FPS — **17/17 passed** (121 asserts)
- `test_combat.gd` at 60 FPS — **17/17 passed** (121 asserts)
- Known headless note: 2 ObjectDB instances reported at exit in standalone `combat-30` run (`AudioService` cleanup added in `_exit_tree()`).

## Deferred checks

- Manual audio listening review, CRT/high-contrast visual screenshots, fullscreen transition check on native Windows, and physical controller checks remain deferred for M13 QA.
- Rollback point before M11: `af307e4` (M10).
