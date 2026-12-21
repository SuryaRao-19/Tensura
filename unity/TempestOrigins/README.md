# Tempest Origins — Unity 6 (URP) Edition

Clean **Unity 6 (URP)** port foundation for **Tempest Origins** (private unofficial *Tensura* fan game), branched on `unity-6` while keeping the verified Godot `4.7.2` baseline intact on `work` (`b5a321b`, `170/170` tests).

## Architecture

- **`Assets/Scripts/Core/`** — Pure, engine-agnostic **C# 9** RPG core (zero `UnityEngine` references), compiled directly by both Unity 6 and `dotnet test`:
  - `GoodsCatalog.cs` — Full 62-item catalog (`Material`, `Provision`, `Blade`, `Armor`, `Charm`, `Decor`, `Shield`, `ManaBrew`, `Accessory`), crafting recipes, strict zero-arbitrage pricing (`sell = buy / 2`), atomic `Exchange()`.
  - `PlayerProgression.cs` — Levels `1–50`, XP curve (`45 + 22*L + 6*L^2`), `VIT/STR/AGI/MAG/STA` attributes, Slime vs. Human passives, shield block/parry/resist tiers, `Gluttony` on-kill HP+MP restore (`×1.25` Slime bonus), strict `Decode()` save validation.
  - `CombatState.cs` — Fixed-tick stamina/parry/dodge/charge combat simulation (`PARRY_REARM = 0.18s`, fresh-press gate, no poison parry, heavy charge holds stamina until release, melee MP recovery + combo bonus, elemental synergies: `Corrode Break`, `Storm Shock`, `Ignition Burst`, `Predator Counter`).
  - `SaveModel.cs` — Atomic JSON save/load with `.bak` backup & rollback safety (no live state mutation on failure).
  - `RestShrineService.cs` — 12-page Shrine/Ledger controller (Rest, Attributes, Skill Ranks, Travel, Equipment, Satchel, 4 Merchant Stalls, Sell, Codex & Bonds) with transactional rollback on save error.
  - `AnimePortraitCatalog.cs` — Metadata (`Roles`, `Descriptions`, `Quotes`, `StudyMap`, `Roster`) for all 13 studio-painted `512×512` bust portraits in `Assets/Resources/AnimePortraits/`.
- **`Assets/Scripts/Runtime/`** — Unity MonoBehaviour bridges:
  - `AnimePortraitLoader.cs` — `Resources.Load<Texture2D>("AnimePortraits/" + key)` with dictionary cache.
  - `PlayerController2D.cs` — Unity Input System movement, dodge, light/heavy charge, guard/parry, 5-slot skill hotbar, and R3 target lock-on (`LT + R3` opens gear, matching the `work` fix).
- **`Assets/Scripts/UI/`** — Dark obsidian (`#0b0d10` / `#171b22` / `#30363d`) + violet (`#8b5cf6`) + gold (`#ffd992`) UI shells:
  - `DialogueUI.cs` — JRPG portrait dialogue bar with role subtitle and blinking prompt.
  - `ShrineUI.cs` — 12-page Shrine, Merchant, Equipment, Satchel, and Codex & Bonds UI shell.
- **`Assets/Resources/AnimePortraits/`** — 13 painted `512×512` bust portraits (`benimaru`, `gobta`, `great_sage`, `ifrit`, `ranga`, `rigurd`, `rimuru_human`, `rimuru_slime`, `shion`, `shizu`, `shuna`, `souei`, `veldora`).
- **`Assets/Resources/Data/`** — Exported JSON data (`chapters.json`, `characters.json`, `dependencies.json`, `quests.json`, `skills.json`, `world.json`).

## Running Standalone C# Core Tests (No Unity Editor Required)

```powershell
dotnet test unity/TempestOrigins.Core.Tests/TempestOrigins.Core.Tests.csproj
```

## Opening in Unity 6 (Free Personal License)

1. Launch **Unity Hub** (already installed via `winget` as `Unity.UnityHub`).
2. Sign in to a free **Unity Personal** account and install **Unity 6 LTS (`6000.0.x`)** with **Windows Build Support (IL2CPP/Mono)**.
3. Click **Add → Add project from disk** and select `unity/TempestOrigins`.
4. Unity will resolve `Packages/manifest.json` (URP, 2D Feature, Input System, Cinemachine, uGUI, Newtonsoft JSON, Test Framework) and regenerate `Library/` locally.
   - If Unity prompts to update `ProjectSettings/ProjectVersion.txt` to your installed `6000.0.x` patch, accept the upgrade.
   - Switch **Project Settings → Player → Active Input Handling** to **Input System Package (New)**.

## Free Optional Assets & Tools (Zero Paid Dependencies)

- **URP 2D Lights / Tilemap** — included via `com.unity.render-pipelines.universal` and `com.unity.feature.2d`.
- **3D Anime Option (Later)**: [UniVRM](https://github.com/vrm-c/UniVRM) (MIT) + VRoid Studio (free) + [Mixamo](https://www.mixamo.com/) animations + [Quaternius CC0](https://quaternius.com/) environments.
- **No ripped anime/manga/ROM audio or sprites** and **zero networking in v1**.

## Remaining Portrait Backlog (8)

Still pending image-gen quota: `hakurou`, `kurobe`, `kaijin`, `gazel`, `gabiru`, `treyni`, `gelmud`, `geld_orc`.
