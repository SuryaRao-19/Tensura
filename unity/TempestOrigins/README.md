# Tempest Origins — Unity 6.7 (URP) Edition

Complete **6-phase Unity 6.7 LTS (`6000.7.1f1`, URP `17.7.0` 2D)** edition of **Tempest Origins** (private unofficial *Tensura* fan game), branched on `unity-6` while keeping the verified Godot `4.7.2` rollback baseline intact on `work` (`b5a321b`, `170/170` tests).

## Completed Phases (1–6)

- **Phase 1 — Core Hygiene & Modular Split:** `SaveModel` **v2** (`v1 → v2` migration + atomic `.bak` recovery), `GameSessionController`, object-pooled `CombatVfxPool` & `ParticleBurstSystem`, `IInteractable`, full Stronghold stat recalculation.
- **Phase 2 — World, *Tempest Square*, Sprites & Collision:** **6 connected zones** (`Sanctuary Cave → Tempest Square → Storm Cavern Entry → Veldora's Seal → Crystal Depths → Ember Crucible`), **4 physical Stronghold building plots** (`smithy`, `herb_farm`, `residence`, `research`), distinct sprite sheets for **`gobta`**, **`benimaru`**, and **`crystal_stalker`**, tangent-space **`*_n.png` normal maps**, `PixelArtImporter`, and `RoomCollision` obstacle sliding.
- **Phase 3 — Settings `[O]`, Stat-Diff Preview & Clickable UI:** Persistent `tempest_settings.json` (`MasterVolume`, `Muted`, `Difficulty` `Story/Normal/Hard`, `ScreenShake`, `DamageNumbers`), live **Equipment Stat-Diff preview**, clickable Title & bottom action toolbar, `ui_click` SFX, and reusable `TempestUguiBuilder`.
- **Phase 4 — 30-Skill Engine, Weaknesses, 4 Bosses & Epilogue:** `SkillBehaviorEngine` classifying all **30 skills** from `skills.json` (`Projectile`, `SelfHeal`, `SelfBuff`, `AoENova`, `DashStrike`, `PredatorDevour`), elemental weakness matchups (`WEAK!`/`RESIST`), **`black_serpent`** & **`orc_disaster`** boss sprite sheets + multi-phase fights, `CampaignState` chapter tracker (`C1 → EPILOGUE`), and **Birth of Tempest** credits/free-roam overlay.
- **Phase 5 — Zone Music, Foley, Lightning & Bloom VFX:** 3 distinct synthesized looping BGM themes (`cave`, `village`, `boss`), surface footsteps (`step_stone`/`step_grass`), `shatter`/`coin` cues, zone-tinted ambient motes (pollen/embers/magicules), jagged **`LineRenderer` `Storm Shock` chain lightning bolts**, and URP **Global `Bloom` Post-Process Volume**.
- **Phase 6 — Win64 Build Script & Release QA:** `TempestEditorSetup.BuildWindows()` targeting `builds/unity/TempestOrigins.exe`, plus full end-to-end **campaign + corrupt `.bak` recovery** automated test (`25/25` xUnit green).

## Controls

| Key / Input | Action |
|---|---|
| `WASD` / Arrows / Left Stick | Move |
| `Space` / South | Dodge (i-frames + cyan afterimages) |
| `J` / West | 3-hit light combo (restores MP + combo bonus) |
| `K` (hold & release) / North | Heavy charged slam (high poise damage) |
| `Shift` / `LB` | Guard / Fresh-press Parry (`0.18s` rearm; poison never parries) |
| `1`–`5` | Cast skill hotbar (rank-scaled, elemental weaknesses) |
| `H` | Quick-heal Hipokute charge |
| `Q` | Toggle **Slime ↔ Human** form & perks |
| `F` / `R3` | Cycle lock-on target |
| `E` | Interact (Shrine / Portal / NPC / Veldora's Seal) |
| `Tab` / `LT + R3` | 12-page **Shrine, Equipment Stat-Diff, Shops & 21-Portrait Codex** |
| `G` | **Tempest Stronghold** builder (`Tempest Square` physical props) |
| `C` | **Quest Chronicle** (`quests.json` branching side quests) |
| `T` | JRPG **Story Dialogue** bar (21 painted anime portraits) |
| `O` | **Settings** (Volume, Mute, Difficulty, Screen Shake, Damage Numbers) |
| `M` / `B` / `R` | Mute Audio / Next Zone / Reset Zone |

## Automated Core & QA Tests (No Unity Editor Required)

```powershell
dotnet test unity/TempestOrigins.Core.Tests/TempestOrigins.Core.Tests.csproj
```

## Standalone Windows x64 Build

- **From Unity Editor:** `Tempest Origins → Setup URP 2D & Build Sanctuary Scene` (adds Bloom Volume), then `Tempest Origins → 3. Build Windows x64 Standalone` → outputs `builds/unity/TempestOrigins.exe`.
- **Headless CLI (close Editor first):**
  ```powershell
  "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -quit -batchmode -nographics -projectPath unity\TempestOrigins -executeMethod TempestOrigins.EditorTools.TempestEditorSetup.BuildWindows
  ```

## Assets & Constraints

- **21/21** original painted `512×512` anime bust portraits in `Assets/Resources/AnimePortraits/`
- **12** pixel-art sprite sheets (`+ *_n.png` normal maps) in `Assets/Resources/Sprites/`
- **4** Stronghold buildings (`+ *_n.png` normal maps) in `Assets/Resources/Buildings/`
- **6** environment backdrops in `Assets/Resources/Environments/`
- **100% free & offline** at runtime; zero ripped anime/manga/ROM assets; zero networking in v1.
