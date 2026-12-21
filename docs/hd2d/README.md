# HD-2D Visual, Transition & Audio Upgrade

**Surya Rao · LucidForge Studios**

![HD-2D Title Screen](title.png)

![HD-2D Storm Dragon Sanctuary Slash VFX](sanctuary.png)

## What changed

- **True 3D HD-2D Storm Dragon Sanctuary (`game/hd2d/`)**:
  - `hd2d_textures.gd`: Procedural pixel-art PBR albedo + normal maps (carved slate flagstone, stratified cliff wall), glossy 32×28 Rimuru slime billboard, and soft glow dots.
  - `hd2d_cave.gd` / `.tscn`: `ACES` Filmic tone mapping, HDR bloom/glow, exponential fog, directional moonlight shadows, animated GLSL water pool (`water_hd2d.gdshader`), rotating arcane altar circle (`magic_ring.gdshader`), four flickering shadow-casting amber lanterns, six hexagonal crystal spire clusters, additive magicule particles, and sweeping intro banner.
  - Playable showcase (`Practice → HD-2D Showcase`): `WASD` move, `Shift` dash with afterimages, `Space` jump, `J`/`Q`/`E`/`R` glowing crescent slashes (`slash_arc.gdshader`) against respawning Crystal Wisps, `C` Slime ↔ Human toggle, `V` camera modes, `Esc` return via transition wipe.
- **Live 3D HD-2D Title Screen (`game/ui/title.gd`)**:
  - Smooth `GradientTexture2D` obsidian left scrim over the live orbiting HD-2D diorama, dark-obsidian (`#0b0d10`) + violet (`#8b5cf6`) + gold (`#ffd992`) JRPG button styling.
- **Cinematic JRPG Transitions (`game/ui/screen_transition.gd`, `shaders/transition.gdshader`)**:
  - Diagonal blade wipe, centered iris, and diamond crystal grid dissolves wired across title navigation.
- **Global 2D Upgrade**:
  - Obsidian/violet HUD cards & dual-tone HP/MP bars (`cave_hud.gd`), glowing portrait pedestal & violet border (`story_panel.gd`), layered violet/cyan/white slash ribbons & dash afterimages (`combat_effects.gd`).
  - Upgraded procedural offline audio (`audio_service.gd`): multi-voice detuned chord pad + melody + bass + feedback delay tail at 22,050 Hz across all 8 regional themes.
- **Tests (`game/tests/test_hd2d.gd`)**: Verifies shader compilation, PBR textures, transition safety, HD-2D scene actions, and layered audio loops.
