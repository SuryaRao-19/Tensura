# Full Cel-Shaded 3D Upgrade (Option B · `0.14.0`)

**Surya Rao · LucidForge Studios**

![Full 3D Title Screen](3d_title.png)

![Storm Dragon Sanctuary 3D](3d_sanctuary.png)

![Tempest Square 3D at Dusk](3d_tempest.png)

![The Ember Ring — 3D Ifrit Boss](3d_ember.png)

## Architecture

- **Headless Blender `5.3.1` Asset Pipeline ([tools/blender/build_assets.py](../../tools/blender/build_assets.py)):** Exports 9 multi-material `.glb` models into `game/assets/models3d/` (editable anytime in Blender GUI):
  - Environments: `cedar_tree.glb`, `rune_arch.glb`, `crystal_cluster.glb`, `brazier.glb`, `tempest_gate.glb`, `boulder.glb`
  - Characters & Bosses: `rimuru_human_3d.glb`, `ifrit_3d.glb`, `direwolf_3d.glb`
- **Custom Godot 4.7 Cel-Shading & Ink Shaders (`game/shaders/`):**
  - `toon_cel.gdshader` — 3-band anime cel ramp with cool shadow tint, specular dot & Fresnel rim light
  - `slime_3d.gdshader` — glossy translucent wobbling 3D Rimuru Slime with core glow & Fresnel rim
  - `ink_outline.gdshader` — inverted-hull anime ink outlines (`cull_front`)
- **Playable Full 3D Action RPG ([game/rpg3d/world3d.gd](../../game/rpg3d/world3d.gd)):**
  - `Practice → Play Full 3D (Option B)` (plus live 3D diorama behind the Title Screen)
  - 3rd-person **orbitable camera** (**right-mouse drag** orbit, **mouse wheel** zoom)
  - 3 connected realms (`Storm Dragon Sanctuary` → `Tempest Square at Dusk` with 3D Ranga → `Ember Ring` 2-phase 3D **Ifrit** boss)
  - `C` switches **3D Slime ↔ 3D Human Rimuru**, `J`/`Q`/`E`/`R` slashes & magic (`Q` Water Blade deals 2× weakness damage), `Space` jump dodge, `Enter` portal travel, `Esc` return via wipe transition.

## Multi-Week Roadmap (Free Tools Only)

1. **Rigged Skeletal Characters:** Open `rimuru_human_3d.glb`, `direwolf_3d.glb`, and `ifrit_3d.glb` in **Blender 5.3** to refine facial topology, add an armature/rig, and export idle/run/attack/cast animations (or adapt CC0/VRM base meshes with license verification).
2. **Painted Stylised Textures:** Author crisp hand-painted textures in **Pixelorama 1.2.4** / **Blender Texture Paint** and wire UV albedo/roughness/normal maps into `toon_cel.gdshader`.
3. **Full 3D World Port:** Expand the 3 showcase realms into all 24 campaign maps (`world.json`) with NPC dialogues, quest markers, Predator absorption cinematics, and companion AI driven by the existing tested domain logic (`Chronicle`, `Requests`, `Village`, `PartyBook`).
4. **Polish & Sound:** Layer richer ambient SFX, footsteps, voice-free synth swells, and boss entrance cutscenes using **FFmpeg** + offline Godot audio buses.
