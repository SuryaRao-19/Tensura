# *Tempest Origins* — Unified Dimraeth-Style HD-2D & Full RPG Core Foundation

> **Status:** Architecture foundation for Codex implementation (no runtime code changed in this commit).
> **Companion Doc:** [dimraeth_blueprint.md](dimraeth_blueprint.md)
> **Repo Anchor:** branch `work`, `0.16.0` (`152/152` tests passing, `tools/ci.py --export` green).

---

## 1. Goal & Non-Negotiable Architecture Rules
Turn *Tempest Origins* into **one unified, Dimraeth-caliber HD-2D Anime Action-RPG**—NOT separate prototype modes (`2D campaign` vs. `HD-2D` vs. `3D`).

1. **One Unified Game Loop:** `Continue` / `New game` launches into the cohesive HD-2D world with full story, quests, leveling, skills, gear, shops, shrines, and bosses. Do **not** hide core RPG features behind `Practice`.
2. **Cohesive Visual Bar (Closing the *Dimraeth* 2D Gap):**
   - Pick **one consistent pixel/texel density** across characters, props, and tiles. Stop mixing procedural 3D humanoid cones/spheres with flat pixel sprites.
   - Moody, value-contrasted dark-fantasy palettes so glowing spells, campfires, eyes, telegraphs, and interactables pop.
   - Grounded world density authored with **Tiled `1.12.2`** (now installed locally): curved winding paths, Y-sorted trees/roofs/arches, elevation, environmental storytelling props (crates, fences, signposts, herbs, drying racks, rubble), soft contact shadows, and 2D normal-mapped dynamic point lights.
   - Replace procedural `game/assets/hd2d_cast/` sprites progressively using **Pixelorama `1.2.4`** (or approved CC0/artist-made sheets) with clear **Anticipation → Strike → Follow-Through**, dodge roll, guard, parry, and hit-stagger frames.
   - Keep **all 10 studio-quality painted anime bust portraits** (`game/assets/anime_portraits/` via `AnimePortraits.resolve(...)`) across conversations, shops, shrines, and NPC services. Expand to the remaining 11 story characters when ready.
3. **Preserve Existing Contracts (`spec/v3/AGENTS.md`):**
   - Keep all **304** planned rows in `spec/v3/data/feature_backlog.csv`, all M05 frozen studies (`game/assets/studies/`), canonical unlock gates, and `dependencies.lock.json` intact.
   - Strictly **offline & free**; zero ripped anime/manga/ROM sprites, audio, or dialogue; **no networking in v1** (`docs/m14/README.md`).
   - Keep `builds/`, `.cache/`, secrets, and CRLF-only `.import` churn out of Git.

---

## 2. Installed Free Toolchain (Ready to Use)
| Tool | Installed Version | Role |
|---|---|---|
| **Godot** | `4.7.2-stable` (`.cache/bin/Godot_v4.7.2-stable_win64_console.exe`) | Engine, shaders, GUT tests, Win64 export |
| **Tiled Map Editor** | `1.12.2` | Handcrafted isometric/2D maps & stronghold grids |
| **Pixelorama** | `1.2.4` | Animated multi-frame pixel sprite sheets |
| **Audacity** | `4.0.2` | SFX trimming, normalization, loop mastering |
| **LMMS** | `1.2.2` | Original looping JRPG music tracks |
| **Blender** | `5.3.1` | HD-2D environment `.glb` props/architecture only |
| **Python / `gdtoolkit`** | `3.13` / `gdlint 4.8.0` | Asset checks, CI, GDScript linting |

---

## 3. Core RPG Systems Specification

### 3.1 Level, XP & Attribute System
**New module:** `game/rpg/player_progression.gd` (pure `RefCounted`, deterministic, unit-testable, zero UI dependency).

- **Level range:** `1` → `50` (soft-capped cleanly for early Season 1 pacing).
- **XP curve:** `xp_to_next(level) = roundi(45 + 22 * level + 6 * level * level)`
  - Level 1→2: `73 XP` (3–4 cave foes)
  - Level 5→6: `305 XP`
  - Level 10→11: `865 XP`
- **XP sources:** Standard foes (`18–45 XP`), rare foes (`90–140 XP`), mini-bosses/bosses (`180–500 XP`), quests (`60–220 XP`), landmarks (`25 XP`).
- **Level-Up rewards:**
  - `+3 Attribute Points` (spent at **Rest Shrines**)
  - `+1 Skill Point` (unlocks/ranks up active & passive skills)
  - Refills HP/MP/Stamina + burst VFX + **Great Sage** notification (`AnimePortraits.resolve("Great Sage")`)
- **Attributes (`data.rpg.stats`):**
  | Stat | Per Point Effect |
  |---|---|
  | `vitality` | `+12 Max HP`, `+0.5%` potion efficiency |
  | `strength` | `+2.5` melee power, `+1%` poise break |
  | `agility` | `+2.5` stamina max, `+2%` move/attack speed, `+0.5%` dodge grace |
  | `magicule` | `+10 Max MP`, `+2.5` spell power, `+0.8/s` MP regen |
  | `stamina` | `+8 Max Stamina`, `+2.0/s` stamina regen, `-1%` block stamina cost |
- **Form Passives (Canon Slime vs. Human):**
  - **Slime Form:** `+20%` magic resist, passive HP/MP regen when out of combat, `+25%` **Gluttony** absorption bonus, immune to knockback flinch on light hits.
  - **Human Form:** `+15%` katana attack speed, `+20%` parry timing window, `+10%` crit chance, enables **Shield/Weapon** visual & counter-slash bonus.

---

### 3.2 Skill System, 5-Slot Rotation & Elemental Synergy
**Existing anchors:** `spec/v3/data/skills.json` (30 seeded skills — preserve all 30 IDs!), `game/skills/skill_book.gd`, `game/skills/skill_runner.gd`.

- **Skill Ranks:** Each unlocked skill can be ranked `1` → `5` using **Skill Points** (earned on level-up & boss first-clears). Each rank boosts power `+15%` and/or lowers MP/cooldown cleanly.
- **Categories:**
  - **Active (5-slot rotational bar):** e.g., `water_blade`, `sticky_thread`, `steel_thread`, `poison_breath`, `body_slam`, `acid_shot`, Black Lightning, Flame Skills.
  - **Passive:** e.g., `magic_sense` (highlights hidden loot & telegraph arcs), **Mana Flow** (`+MP regen`), **Iron Guard** (`-block drain`), **Swift Step** (`-dodge cost`), **Blade Mastery** (`+crit`).
  - **Unique:** **Great Sage** (reveals enemy weakness/synergy tips + faster analysis) & **Predator / Gluttony** (on-kill sustain & trait absorption — see §3.3).
- **Melee → Spell Loop (Dimraeth `Concentration` equivalent):**
  - Every landed `J` melee hit restores **`+6 MP`** (`+9 MP` on crit / counter, scaled by **Mana Boost** gear).
- **Elemental Combo Reactions:**
  | Setup Tag | Trigger Tag | Reaction | Effect |
  |---|---|---|---|
  | `water` | `lightning` | **Storm Shock** | Bonus AoE electric burst + `1.2s` stun |
  | `poison` / `web` | `flame` | **Ignition Burst** | Explosive DoT detonation + scorch decal |
  | `perfect_parry` | `melee` | **Predator Counter** | `2.0×` crit slash + `+18 MP` + stagger break |
  | `acid` | `physical` | **Corrode Break** | `+35%` armor shred for `5s` |

---

### 3.3 Predator / Gluttony On-Kill Sustain (Core Signature Mechanic)
**Trigger:** Every enemy defeat (`on_enemy_killed(enemy)`).

- **Immediate Restore Formula (scales with enemy tier + `gluttony_rank` `1..5`):**
  - `hp_gain = roundi(max_hp * (0.06 + 0.02 * gluttony_rank) * tier_mult)`
  - `mp_gain = roundi(max_mp * (0.10 + 0.03 * gluttony_rank) * tier_mult)`
  - `tier_mult`: normal `1.0`, elite `1.6`, rare foe `2.2`, boss `3.5`
  - **Slime Form bonus:** `×1.25` to both HP and MP restored.
- **Game Feel & Presentation:**
  - Swirling violet-cyan absorption tether/arc snaps from defeated foe into Rimuru.
  - Distinct rising chime + floating `+HP / +MP` green/violet numbers + brief pulse ring.
  - **Great Sage** log toast when absorbing a new enemy trait, skill fragment, or first-time boss essence (e.g., `Absorbed: Direwolf Essence — +2% Agility` or `Skill Unlocked: Water Blade`).
  - Also awards **XP**, **Coins**, and **material drops** in the same unified kill transaction (atomic, rollback-safe).

---

### 3.4 Money System, Item Shops & Zero-Arbitrage Economy
**Existing anchors:** `game/inventory/goods.gd` (`ITEMS`, `RECIPES`, `price(id, resale)`), `game/settlement/village_ledger.gd`, `game/settlement/village.gd`.

- **Currency:** Reuse existing coin wallet (display as **Tempest Silver** / `S`, canonical offline fantasy currency).
  - **Earn sources:** enemy kills (`5–18 S` normal, `40–120 S` rare/boss), treasure chests (`15–80 S`), side quests (`30–180 S`), selling surplus drops/gear.
- **Strict Zero-Arbitrage Rule (ALREADY enforced by `test_village.gd`!):**
  - Every resale price stays strictly **`floor(buy_price / 2)`**.
  - Craft inputs valued at retail remain `>=` craft output value so buying→crafting→selling never creates infinite gold.
- **Shops (all accessible in Tempest Square & roadside traders, using `AnimePortraits.resolve(...)`!):**
  1. **Apothecary / Infirmary** (*Shuna*): Hipokute salves, Healing Potions, Moon Tonics, **Mana Tonics**, Antidotes, Stamina Brews, and **buff food** (Tempest Stew, Plum Tea).
  2. **Blacksmith / Armory** (*Kaijin / Kurobe*): Blades, **Shields**, Armor, Upgrade ingots (`ore` + `coal` → tempered tiers). Stock expands as the **Smithy** building upgrades!
  3. **Arcane / Charm Stall** (*Treyni / Research*): **Mana Boost crests**, **Gluttony charms**, elemental ward rings, skill scrolls.
  4. **Roadside Trader** (field encounters): rotating travel supplies & rare materials.
- **Shop UI Contract:** Show side-by-side **Current vs. Equipped stat delta** (green `+` / red `-`), **Coin balance**, **Bag count**, **Buy / Sell / Equip**, and crisp **anime portrait** of the merchant.

---

### 3.5 Combat Gear & Equipment Slots
**Extend `game/inventory/goods.gd` carefully** (preserve all 50 existing `ITEMS` IDs and prices so `test_village.gd` stays 100% green!).

Add **4 real equipped combat slots** (`data.rpg.equipped`):
1. **`weapon`** (Blades — boosts `attack`, `crit`, `element_tag`)
2. **`shield`** (Off-hand — enables **Block mitigation**, **Parry window bonus**, `guard_stability`)
3. **`armor`** (Body — boosts `defense`, `max_hp`, `element_resist`)
4. **`accessory`** (Charm/Relic — **Mana Boost**, `max_mp`, `mp_regen`, `stamina_regen`, `gluttony_bonus`)

**New Equipment Categories to append cleanly to `Goods.ITEMS` (new `TYPES` entries `"Shield"`, `"Tonic"` or keep indices `0..5` untouched and append `6="Shield"`, `7="ManaBrew"` to preserve existing integer indices!):**

| New Item ID | Name | Slot | Price (`S`) | Combat Stats |
|---|---|---|---|---|
| `mana_tonic` | **Mana Potion** | Consumable | `24` | Restores `+45 MP` |
| `mana_elixir` | **Spirit Elixir** | Consumable | `48` | Restores `+85 MP` & `+15%` MP regen for `20s` |
| `stamina_brew` | **Wind Brew** | Consumable | `18` | Restores `+60 Stamina` & `+20%` regen for `20s` |
| `wood_buckler` | **Cedar Buckler** | Shield | `28` | `40%` block, `+0.04s` parry window, `10` stability |
| `iron_shield` | **Iron Shield** | Shield | `58` | `60%` block, `+0.06s` parry window, `22` stability |
| `steel_kite` | **Magic-Steel Shield** | Shield | `112` | `75%` block, `+0.09s` parry window, `36` stability, `+10%` magic ward |
| `aegis_ward` | **Tempest Aegis** | Shield | `165` | `85%` block, `+0.12s` parry window, `50` stability, `+20%` elemental ward |
| `mana_crest` | **Mana Crest** | Accessory | `45` | **`+25 Max MP`**, **`+15%` Mana Boost (spell dmg)** |
| `sage_ring` | **Sage's Band** | Accessory | `88` | **`+40 Max MP`**, **`+1.5/s` MP regen**, `-10%` skill MP cost |
| `gluttony_fang` | **Predator Fang** | Accessory | `72` | **`+25%` Gluttony on-kill HP/MP restore** |
| `ember_cloak` | **Flame-Ward Charm** | Accessory | `64` | **`+30%` Fire resist** (great vs. Ifrit!) |
| `wolf_boots` | **Storm Anklet** | Accessory | `68` | **`+20 Max Stamina`**, `+12%` dash speed |

**Effective Stats Calculation (`PlayerProgression.compute_stats(save)`):**
Always derive live combat stats purely from:
`base + attribute_points + equipped(weapon, shield, armor, accessory) + stronghold_buffs + bond_perks + active_food_buff + form_passive`
— never mutate base stats directly so unequipping/reloading/respeccing can never corrupt a save!

---

### 3.6 Souls-Lite Combat, Rest Shrines & Stronghold Loop
*(Full details in [dimraeth_blueprint.md](dimraeth_blueprint.md); summarized here as the single unified loop.)*
- **Stamina** governs: light/heavy slash, dodge roll (i-frames), guard hold (mitigated by equipped **Shield**), and **Perfect Parry** (triggers hitstop + sparks + `Predator Counter` window!).
- **Telegraphs:** Every enemy & boss shows clear ground/arc windup cues before active hit frames.
- **Rest Shrines (Bonfires):** Refill HP/MP/Stamina & potion charges, save checkpoint via `SaveService`, open **Level Up / Attributes / Skill Ranks / Form Perks**, allow fast travel between discovered shrines, and **respawn non-boss field enemies** (bosses stay cleared).
- **Tempest Square Stronghold:** Loot from kills & gathering feeds directly into **Smithy**, **Infirmary/Apothecary**, **Herb Farm**, **Wolf Pens**, **Research**, and **Great Hall**—visibly upgrading the hub and granting persistent combat buffs + unlocking shop tiers.
- **Recruited NPCs:** `Shuna`, `Benimaru`, `Gobta`, `Ranga`, `Kaijin`, `Rigurd` appear in Tempest Square with **`AnimePortraits.resolve(...)`**, services, quests, and bond-rank passives.

---

## 4. Backward-Compatible Save Schema (`data.rpg`)
Add an **optional, defaulted** `rpg` block inside `SaveService` / `Chronicle` saves so old M01–M16 saves load cleanly with zero breakage:

```json
"rpg": {
  "level": 1,
  "xp": 0,
  "stat_points": 0,
  "skill_points": 0,
  "coins": 40,
  "stats": {
    "vitality": 0,
    "strength": 0,
    "agility": 0,
    "magicule": 0,
    "stamina": 0
  },
  "equipped": {
    "weapon": "knife",
    "shield": "wood_buckler",
    "armor": "vest",
    "accessory": ""
  },
  "skill_ranks": {
    "water_blade": 1,
    "predator": 1
  },
  "hotbar": ["water_blade", "", "", "", ""],
  "gluttony_rank": 1,
  "potion_charges": 3,
  "max_potion_charges": 3,
  "shrines_discovered": ["sanctuary"],
  "last_shrine": "sanctuary",
  "absorbed_traits": []
}
```
*(All fields must validate defensively on load via defaults if missing; failed purchases/equips leave save state completely unchanged.)*

---

## 5. Recommended Implementation Slices for Codex
Execute **one verified slice at a time**, keeping `python tools/ci.py --export` green at every commit:

1. **Slice A — Data & Pure Progression Engine (`game/rpg/`)**
   - `player_progression.gd` (XP curve, level-up, attributes, derived stats, form passives, Gluttony restore math)
   - Extend `game/inventory/goods.gd` (append `Shield` + `ManaBrew` items without breaking existing IDs/prices/arbitrage)
   - Add `rpg` schema + validation/defaults in `SaveService` / `Chronicle`
   - Unit tests: `game/tests/test_rpg_core.gd`
2. **Slice B — Souls-Lite Combat, Gluttony On-Kill & Skill Synergies**
   - Shared stamina, guard, **Shield block/parry**, dodge roll i-frames, telegraphs, input buffering, hitstop, floor decals
   - **Gluttony/Predator on-kill HP+MP restore** + absorption arc VFX + Great Sage toast + atomic XP/coin/loot award
   - 5-slot rotational bar + melee MP restore + **Storm Shock / Ignition Burst / Predator Counter / Corrode Break**
3. **Slice C — Rest Shrines, Level-Up UI, Shops & Equipment Menu**
   - Interactive Rest Shrines (refill, save, allocate attributes & skill ranks, respawn field foes)
   - Merchant Shop UI (Apothecary, Blacksmith/Shields, Arcane/Mana Boost Charms) with **stat delta preview** + **`AnimePortraits.resolve(...)`**
   - Gear Equip UI (`weapon`, `shield`, `armor`, `accessory`) live-updating player combat stats
4. **Slice D — Unified HD-2D World & Visual Cohesion Pass**
   - Author dense **Tiled `1.12.2`** map layouts (winding paths, Y-sorting, props, elevation, contact shadows, normal-mapped dynamic lights)
   - Upgrade `game/hd2d/` sprites progressively via **Pixelorama `1.2.4`** (or approved CC0 sheets) with anticipation/attack/parry/roll/stagger animations
   - Add remaining **11 anime portraits** (`game/assets/anime_portraits/`) and unify the main campaign entry point so `New game` / `Continue` boots straight into the complete RPG loop.

---

## 6. Verification Checklist (Required Before Done)
- [ ] `game/tests/test_rpg_core.gd` covers: XP curve & multi-level-up, attribute stat derivation, Slime/Human passives, **Gluttony on-kill HP+MP restore & Slime bonus**, shield block/parry calculation, **Mana Boost** scaling, zero-arbitrage shop buy/sell (`sell == floor(buy / 2)`), failed purchase leaves save unchanged, save migration from pre-`rpg` save file.
- [ ] Existing `test_village.gd` (fixed prices & zero crafting arbitrage), `test_hd2d.gd` (10 anime portraits), `test_3d.gd`, and `combat-30`/`combat-60` remain **100% green**.
- [ ] Every new script/asset registered in `spec/v3/data/asset_registry.csv`, `docs/m00/check.py`, and `tools/ci.py`.
- [ ] `python tools/ci.py --export` exits `0` with **zero** errors, warnings, orphans, or leaks.
- [ ] No `builds/`, `.cache/`, secrets, or CRLF-only `.import` churn committed; pushed cleanly to `origin/work`.
