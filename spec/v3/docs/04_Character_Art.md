# Character production bible
Use `data/characters.json` as per-character commission briefs. All descriptions are provisional, not verified model sheets. Compare against legal Season 1 frames; record reference URL, episode/time, palette, silhouette, clothing and evolution state. Owner approves front/back/side before animation. No later-season designs.

## Sprite contract
16px tiles, 32×48 humanoid frame, 24×24 slime, 64×64 wolf, bosses 96–192px. Feet pivot bottom center; consistent bounding boxes and separate hitboxes. Four directions (left/right mirror only if asymmetry permits). Idle 4 frames at 6fps; walk 6 at 10fps; run 6 at 14fps; attack 6–8 at 12fps with explicit active frame; cast 6; hurt 3; defeat 6. Export transparent PNG sprite sheets with metadata; portraits 128×128 with neutral, happy, concerned, angry and sad expressions. No antialiasing; nearest filtering; palette 12–24 colors per character. Layer cosmetics only where alignment is proven.
## Review checklist
Silhouette recognizable at actual game scale; hair/eyes/horns/weapon correct; stage-specific outfit; no inconsistent left/right accessories; no stray pixels; frame pivots stable; attack effects separate; portrait matches sprite. Record approval and revision in asset registry.
## Included images
`references/character_concepts.png` is a rough pixel palette/silhouette study, not an anime model sheet. `world_map.png` is gameplay topology, not canon geography. `hud_mockup.png` is a layout concept. Use these as production briefs, not final assets.
