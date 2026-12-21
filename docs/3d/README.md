# Tempest Origins — Next-Gen Cel-Shaded 3D Edition (`0.15.0`)

Private unofficial fan-game 3D redesign powered by **Blender `5.3.1`**, **Godot `4.7.2-stable`**, **custom GLSL cel-shading/sky/grass/lava shaders**, **hand-painted anime UV textures**, and verified **CC0-1.0 Poly Haven** offline resources.

## What's New in `0.15.0`
- **Rigged & Animated Anime 3D Cast** ([build_characters.py](../../tools/blender/build_characters.py)):
  - **Rimuru Tempest (Human Form)** (`rimuru_human_3d.glb`): full humanoid armature, painted golden anime eyes, bangs/side-locks/flowing back hair, tilted Shizu mask, Tempest navy coat, cream fur mantle, violet scarf, katana, and 6 baked NLA clips (`Idle`, `Run`, `Jump`, `Attack1`, `Attack2`, `Cast`).
  - **Rimuru Tempest (Slime Form)** (`rimuru_slime_3d.glb`): custom Fresnel wobbling slime shader + `Idle` animation.
  - **Ranga** (`direwolf_3d.glb`): quadruped Star Wolf armature with `Idle` + gallop `Run` animations.
  - **Shuna** (`shuna_3d.glb`), **Benimaru** (`benimaru_3d.glb`), **Gobta** (`gobta_3d.glb`): living Tempest Square NPCs with painted anime faces, `Idle` / `Wave` animations, and interactive dialogue (`F` / `Enter`).
  - **Ifrit, Lord of Flame** (`ifrit_3d.glb`): blazing boss rig with orbiting obsidian-ember halo shards, clawed gauntlets, `Idle` / `Cast` animations, telegraphed ground eruption rings, and 2-phase combat.
- **Sprawling Open-Horizon Anime Worlds** ([build_world.py](../../tools/blender/build_world.py), [world3d.gd](../../game/rpg3d/world3d.gd)):
  - **Storm Dragon Sanctuary**: subterranean crystal lake, sealing rune arch, giant glowing crystal clusters, slate dais, braziers, distant mountain horizon.
  - **Tempest Square (Great Forest of Jura)**: golden-hour anime village with Grand Great Hall, vermilion Torii gate, 6 timber cottages with glowing shoji windows, arched wooden bridge over a sparkling river, clustered foliage trees, 360+ wind-swaying `MultiMeshInstance3D` grass tufts, living NPCs, and toggleable sky lighting (`T`: Golden Hour / Crisp Day / Starlit Twilight).
  - **The Ember Ring**: flowing molten caldera sea, carved volcanic basalt arena, magma spires, fire braziers, animated 2-phase Ifrit boss.
- **Custom Shaders & Painted Textures** ([gen_textures.py](../../tools/blender/gen_textures.py)):
  - `toon_cel.gdshader` (texture-aware 3-band anime cel shading), `ink_outline.gdshader`, `slime_3d.gdshader`, `anime_sky.gdshader` (procedural clouds/sun/twinkling stars), `anime_grass.gdshader` (curved 3-blade wind tufts), `lava_flow.gdshader`.
  - Offline **CC0-1.0** Poly Haven HDRI & normal maps tracked in [SOURCES.md](../../game/assets/textures3d/SOURCES.md).
- **Smooth HD Live Title Screen**: 1920×1080 linear-filtered live Tempest Square diorama behind the obsidian/violet UI.

## Controls
- **Move / Dash / Jump:** `WASD` / Arrows, `Shift` (sprint & dodge dash w/ i-frames), `Space`
- **Camera:** **Right-mouse drag** to orbit, **Scroll wheel** to zoom
- **Combat:** `J` / LMB Slash, `Q` Water Blade (2× vs Ifrit), `E` Black Lightning, `R` Surge, `C` swap Slime ↔ Human
- **World:** `F` / `Enter` talk to NPCs or enter portals, `1`/`2`/`3` quick-travel realms, `T` cycle sky lighting, `Esc` title

## Screenshots
- `3d_title.png` — Live HD Tempest Square title diorama
- `3d_sanctuary.png` — Storm Dragon Sanctuary crystal lake
- `3d_tempest.png` — Tempest Square, Great Hall, Ranga, Shuna, Benimaru, Gobta
- `3d_rimuru_closeup.png` — Rimuru Human close-up (anime face, eyes, hair, coat)
- `3d_cast_npcs.png` — NPC interaction & dialogue card
- `3d_ember.png` — Volcanic Ember Ring & animated Ifrit boss

## Verified Build (`0.15.0`)
- Clean-room CI (`tools/ci.py --export`): **15 scripts, 151/151 tests (5,755 asserts)**, `combat-30` & `combat-60` passed, zero errors/warnings/leaks.
- `TempestOrigins.exe` SHA-256: `d34d36f3be1a6c49c56525ae86469b92e4f417ddf0b43cf00dd80c385c4b0562`
- `TempestOrigins.pck` SHA-256: `3627efe9cb2d8722fa2ae380ee5522a0c82a2042bd69b76bf501df762d23042d`
