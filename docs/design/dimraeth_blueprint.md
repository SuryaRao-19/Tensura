# Dimraeth Systems Study & Integration Blueprint for *Tempest Origins*

## 1. What *Dimraeth* Is (Reference Summary)
- **Developer / Engine:** Mudtek, built in **Unity (IL2CPP)** as an isometric handcrafted pixel-art Action-RPG with modern lighting, shadows, and VFX.
- **Core Loop:** Deliberate **"Souls-lite" tactical combat** + **multi-layered buildcraft** + **elemental spell synergies** + **stronghold-as-progression-engine** + **recruitable NPCs with quests/services/bonds** + checkpoint resting (**bonfires**) that refill supplies and respawn non-boss enemies.
- **Multiplayer Note:** *Dimraeth* supports 1–8 player co-op; *Tempest Origins* keeps **strictly offline single-player in v1** per `spec/v3/AGENTS.md` (future multiplayer boundaries remain design-only in `docs/m14/README.md`).

---

## 2. Pillar-by-Pillar Mapping into *Tempest Origins* (Godot `4.7.2`)

| Dimraeth Pillar | How It Works | *Tempest Origins* Existing Anchor | Upgrade Target |
|---|---|---|---|
| **Commitment-Based Souls-Lite Combat** | Attacks, dodges, blocks & parries commit animation frames and drain **stamina** (the player's safety margin). Precision **parry** opens counterattacks (e.g., *Slicing Counter*). | `game/combat/`, `game/world/trial.tscn`, `game/hd2d/hd2d_cave.gd` | Add unified **Stamina**, **Guard / Perfect Parry** window (with counter-slash + brief hitstop + spark burst), **Dodge Roll i-frames**, and **telegraphed enemy attack windups** across both `hd2d_cave.gd` and core combat encounters. |
| **Bonfire / Shrine Checkpoints** | Resting refills potions/HP/MP/stamina, enables stat leveling & fast travel, and **respawns standard field foes** (bosses stay defeated). | `game/services/save_service.gd`, `game/journey/chronicle.gd` | Add **Sanctuary / Campfire Shrines** in each realm & campaign stop: refilling Hipokute potions, saving checkpoint, investing **Magicule/Attribute points**, and respawning field monsters. |
| **Spell Rotations & Elemental Synergy** | 5-slot active spell bar where **melee hits restore Concentration/MP** and chaining elements triggers bonus reactions (frost/fire/bleed). | `game/skills/skill_book.gd`, `game/skills/skill_runner.gd`, `game/hd2d/hd2d_cave.gd` | Upgrade to a **5-slot rotational skill bar** where landing `J` melee hits restores **MP/Concentration**; implement **elemental combo reactions** (`Water Blade` + `Black Lightning` = **Storm Shock** stun/AoE; `Flame` + `Web/Poison` = **Ignition Burst**; `Parry` + `Attack` = **Predator Counter**). |
| **Deep Buildcraft & Attributes** | Mixing 8 races × 6 classes + attribute leveling (`STR`/`AGI`/`VIT`/`MAG`/`STA`) unlocking passive perks. | `game/journey/chronicle.gd`, `game/party/party_book.gd`, `game/skills/sage.gd` | Keep Rimuru's canon forms (**Slime / Human**) and **30 planned skills**; add **Attribute Point leveling** (`Vitality`, `Strength`, `Agility`, `Magicule`, `Stamina`) + **Slime vs. Human passive stance perks** (Slime = regen/resist/absorb; Human = parry/blade crit/combo speed) + **Great Sage skill synergy analysis**! |
| **Stronghold as Progression Engine** | Grid-snapped base building (farms, quarries, crafting stations) fed by expedition loot that yields **real buffs, potions, and gear upgrades**. | `game/settlement/village.gd`, `village_plan.gd`, `village_ledger.gd`, `hub.gd` | Turn **Tempest Square** (`hd2d_cave.gd` + `village.gd`) into a **live playable stronghold**: gathered loot (Hipokute herbs, Magic Ore, Direwolf hides, Ember Cores) directly builds/upgrades **Forge**, **Apothecary**, **Herb Farm**, **Wolf Pens**, **Great Hall**, and **Dwellings** granting persistent HP/MP/potions/gear/food buffs before each expedition. |
| **NPC Recruitment, Services & Bonds** | Rescued NPCs populate the stronghold, unlock services/shops/side quests, and deepen relationships. | `game/party/party_book.gd`, `game/quests/requests.gd`, `game/ui/anime_portraits.gd` | Hook existing recruited cast (**Shuna, Benimaru, Gobta, Ranga, Rigurd, Kaijin, Shizu, Veldora**) directly into **Tempest Square** with **painted anime bust portraits** (`AnimePortraits.resolve(...)`), quest markers, shop/forge interactions, and bond-rank passive perks. |
| **HD-2D Visual Identity** | Crisp isometric pixel-art sprites inside richly lit 3D-depth environments with modern shadows, particles, and lighting. | `game/hd2d/hd2d_cave.gd`, `game/assets/hd2d_cast/`, `game/assets/anime_portraits/` | **Keep HD-2D as the primary visual direction** (no procedural primitive 3D humanoid characters!). Improve sprite detail & facing angles, add **real anime portraits for remaining 11 characters**, and connect the **actual main campaign** (`New game` / `Continue`) into this cohesive HD-2D world rather than leaving it behind a side button. |

---

## 3. Current Repository State (Handoff Snapshot)
- **Branch / Tip:** `origin/work` at `a671352` (`0.16.0`)
- **Engine:** Godot `4.7.2-stable` (`.cache/bin/Godot_v4.7.2-stable_win64_console.exe`), Python `3.13`, Blender `5.3.1` (for environment `.glb` architecture only — do **NOT** generate primitive 3D humanoid characters).
- **CI Gate:** `python tools/ci.py --export` — currently **PASSED**: **15 scripts, 152/152 tests (5,775 asserts)**, `combat-30`/`combat-60` `17/17`, all 12 scenes boot cleanly in source & packed `.pck`, zero warnings/errors/leaks.
- **Already Shipped:**
  - **10 studio-quality painted anime bust portraits** (`512×512` PNG) in `game/assets/anime_portraits/` wired via autoload-free `AnimePortraits.resolve(...)` (`game/ui/anime_portraits.gd`) into **both** `game/chapter/story_panel.gd` (main campaign) **and** `game/hd2d/hd2d_cave.gd` (2.5D world).
  - **3 connected HD-2D realms** (`sanctuary`, `tempest`, `ember_ring`) combining Blender environment `.glb`s (`tempest_shrine_hall`, `tempest_house`, `tempest_gate`, `stone_bridge`, `anime_tree`, `lantern_post`, `magma_pillar`, `rune_arch`, `mountain_ridge`), custom shaders (`anime_sky`, `anime_grass`, `lava_flow`, `water_hd2d`, `magic_ring`, `slash_arc`), and HD-2D pixel-art character sprites casting real directional shadows.
  - **All 24 maps & 304 planned backlog rows preserved** across M00–M14 (`docs/m00/check.py` enforces exact `asset_registry.csv` coverage and SHA-256 locks).

---

## 4. Non-Negotiable Constraints (`spec/v3/AGENTS.md`)
1. **No side demos:** Wire new combat, shrine, attribute, synergy, and stronghold systems directly into the **main playable game loop** (`hd2d` + campaign state), not an isolated `Practice` sandbox.
2. **Preserve existing invariants:** Keep all **304** rows in `spec/v3/data/feature_backlog.csv`, all M05 frozen review studies (`game/assets/studies/`), canonical chapter gates, and `dependencies.lock.json` untouched.
3. **Offline & free only:** Zero paid services, zero network calls in v1, zero ripped anime/manga/ROM audio or sprites.
4. **Verify end-to-end:** Run `python tools/ci.py --export` before every milestone commit; register every new asset/module in `spec/v3/data/asset_registry.csv`, `docs/m00/check.py`, and `tools/ci.py`.
5. **Visual quality bar:** Keep **HD-2D + painted anime portraits** (never revert to procedural Blender cone/sphere character mannequins).
