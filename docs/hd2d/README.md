# HD-2D / 2.5D Complete Upgrade & Character Redesign

**Surya Rao · LucidForge Studios**

![HD-2D Title Screen](title.png)

## Three Connected Playable 2.5D Realms (`Practice → Play 2.5D (HD-2D)`)

![Storm Dragon Sanctuary](realm_sanctuary.png)

![Tempest Square at Dusk](realm_tempest.png)

![The Ember Ring — Ifrit Boss Arena](realm_ember.png)

## Redesigned Multi-Frame Animated Cast (`game/assets/hd2d_cast/`)

![Redesigned HD-2D Cast Preview](cast_preview.png)

Generated deterministically by [tools/hd2d_cast.py](../../tools/hd2d_cast.py) (100% original pixel-art studies, binary alpha, dark outlines, cel-shaded ramps, real animation strips) and animated in 3D by [game/hd2d/hd2d_sprite.gd](../../game/hd2d/hd2d_sprite.gd):

- **`rimuru_slime.png`** (`48×40`) — `idle` (4f with blink), `hop` (6f squash-stretch arc), `attack` (4f lunge)
- **`rimuru_human.png`** (`64×64`) — `idle` (4f), `walk` (6f), `attack` (4f katana swing), `cast` (4f aura ring); silver-ice hair, brow mask, violet scarf, obsidian Tempest coat
- **`shuna.png`** (`64×64`) — `idle` (4f), `wave` (4f); sakura hair, ivory horns, white haori, scarlet sash
- **`goblin_scout.png`** (`64×64`) — `idle` (4f), `walk` (4f); emerald scout with tunic & blade
- **`direwolf.png`** (`80×64`) — `idle` (4f), `run` (4f galloping Ranga companion with star horn)
- **`ifrit.png`** (`96×96`) — `idle` (4f), `cast` (4f); towering flame spirit with volcanic horns, ember crown & fire mantle
- **`ember_wisp.png`** (`48×48`) — `float` (4f); glowing crystal/magicule enemy with orbiting shards

## Realm Progression & Combat

1. **Storm Dragon Sanctuary (`sanctuary`)**: Glowing blue GLSL water pool, rotating arcane altar ring, flickering shadow-casting amber lanterns, hexagonal crystal spires, animated `Ember Wisp` enemies, east portal to Tempest Square.
2. **Tempest Square at Dusk (`tempest`)**: Warm sunset fog & long directional shadows, layered 3D cedar forest trees, **Shuna** & **Gobta** NPCs (press `Enter` to talk), **Ranga** galloping companion, west portal back to Sanctuary, east portal to Ember Ring.
3. **The Ember Ring (`ember_ring`)**: Volcanic basalt arena over animated crimson magma shader, burning braziers, **Ifrit** 2-phase boss with sweeping flame projectiles, **Water Blade (`Q`) deals 2× weakness damage**, floating damage pops, hitstop, dodge jump (`Space`), victory banner, and portal back to Tempest Square.

## Free Open-Source Tools Installed Locally

- **Godot `4.7.2-stable`** (MIT) — locked in `dependencies.lock.json`
- **Pixelorama `1.2.4`** (MIT) — pixel-art & sprite-sheet animation editor
- **Blender `5.3.1`** (GPL) — 3D prop/environment modeling & baking
- **FFmpeg `9.0.1`** — audio/video processing
- **Python `numpy 2.3.5` + `scipy 1.17.0` + `Pillow 12.3.0`** — procedural PBR maps, sprite sheets & audio synthesis
