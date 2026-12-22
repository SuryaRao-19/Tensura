# Tempest Origins — Full Season 1 Master Architecture & Design Specification

> **Status:** Foundation Pushed on `unity-6` — Ready for Codex Execution (`P1 -> P12`)  
> **Target Engine:** Unity `6000.7.1f1` LTS (`DX12`, URP `17.7.0` 2D, Input System, Cinemachine, uGUI / TextMeshPro)  
> **Godot Rollback Baseline:** Branch `work` @ `b5a321b` (`170/170` CI tests) — **DO NOT MODIFY**  
> **Active Unity Branch:** `unity-6` (last code commit before handoff: `1068072`, `30/30` xUnit green, `TempestOrigins.exe` builds & runs)  
> **Core Principle:** Upgrade the prototype into a **full-scale, commercial-indie-grade anime ARPG/JRPG** covering **all 24 episodes of *Tensura* Season 1 (LN Vols. 1–4)**.

---

## 1. Executive Diagnosis — Prototype vs. Target Game

| Area | Current Prototype (`unity-6` @ `1068072`) | Target Full Season 1 Game |
|---|---|---|
| **Story Scope** | `StoryScript.cs` = 14 short beats; stops at Orc Disaster (`Ep 14`) | **12 full Acts** spanning **Ep 1–24** (incl. Gazel Duel, Milim, Charybdis, Engrasia & Ramiris/Spirits), `~12–16 hours` target |
| **Chapter Size** | Ch. 1 = 4 small cave rooms (~12 min); other chapters unbuilt | **4–9 handcrafted connected zones per Act** (`86` target zones) + hubs, dungeons, side quests, secrets, interludes |
| **Main Menu** | Flat `OnGUI` box with 2–3 buttons over dark fill | **Full animated uGUI Main Menu** (`MainMenu.unity`) with live parallax scene, 3 rich Save Slots, Chapter Select, Settings, Codex, Credits |
| **Conversations & Art** | Single static `512x512` bust per character (21 PNGs); plain bottom box | **Dual-portrait anime VN stage**, 6–8 expressions per main cast (`768x768` transparent), lip-dim/spotlight, breathing/motion, Backlog/Auto/Skip, Event CGs |
| **Field Combat** | Basic `J`/`K`/`Shift`/`Space` + 3 skills in `OnGUI` | Smooth **HD-2D ARPG** with combo strings, cancel windows, directional telegraphs, status reactions, Predator weaken-and-devour |
| **Boss Battles** | Same top-down circle fight as normal mobs | **Dedicated JRPG Choice-Based Boss Scene** (`BossBattle.unity`) — Turn/ATB timeline + Command Deck + **Active Parry / Timed Hit QTE rings** + Break Shields + multi-phase scripts |
| **Skill System** | Flat 30-entry `skills.json` list; no tree or unlocks | **8-branch interactive Constellation Skill Tree** (`47` starter nodes in `skill_tree.json`), prerequisites, Predator gates, Passives, Ranks `1->5`, **Gluttony evolution**, 3 Loadout presets |
| **UI Technology** | Immediate-mode `OnGUI` | **Retained-mode uGUI + TextMeshPro** with dark obsidian (`#0b0d10` / `#171b22` / `#30363d`), violet (`#8b5cf6`), gold (`#ffd992`) design system & gamepad focus |

---

## 2. Full Season 1 Act Breakdown (Episodes 1–24)

| Act | Title | Anime Eps | Est. Playtime | Zones | Key Cast (Canon-Locked) | Major Boss(es) — JRPG Mode | Key Unlocks |
|---|---|---|---|---:|---|---|---|
| **00** | **Prologue: Second Life** | Ep 1a | `15 min` | 5 | Satoru, Junior, Fiancée, Night Clerk, Great Sage, Rimuru (Slime) | None (3 optional crossing memories) | `Predator`, `Great Sage`, `Water Blade`, memory reflection flags |
| **01** | **Storm Dragon Cave** | Ep 1b–2 | `60 min` | 8 | Rimuru (Slime), Great Sage, Veldora | **Brood Keeper** (Elite), **Black Serpent** (Optional), **Tempest Seal Trial** | `Body Slam`, `Sticky Thread`, `Steel Thread`, `Poison Breath`, **4/4 Echo Pearl**, **Tempest Naming Pact** |
| **02** | **Village of the Weak** | Ep 3–4 | `75 min` | 8 | Rigurd, Gobta, Haruna, Elders, Direwolf Alpha, **Ranga** | **Direwolf Alpha** (multi-phase w/ adds) | Naming System, `Acid Shot`, `Magic Sense`, `Black Lightning`, **Ranga Assist** |
| **03** | **Armed Nation of Dwargon** | Ep 4–6 | `90 min` | 9 | Kaijin, Garm, Dold, Myrd, Vesta, King Gazel | **Armorsaurus** (Mine Boss), **Vesta Courtroom Debate** | Stronghold **Smithy**, `Fire Bolt`, `Stone Guard`, `Flame Guard`, Magisteel Gear |
| **04** | **Flame and Mask** | Ep 6–8 | `85 min` | 8 | **Shizu**, Ellen, Kaval, Gido, **Ifrit** | **Ifrit** (3-phase: *Flame Whip*, *Clones*, *Flare Circle*) | **Human Form Unlock**, **Anti-Magic Mask**, `Flame Tornado`, `Shadow Step`, `Sword Slash`, `Mimic: Human` |
| **05** | **Six Ogre Survivors** | Ep 9–10 | `75 min` | 8 | **Benimaru**, **Shuna**, **Shion**, **Souei**, **Hakurou**, **Kurobe** | **Ogre Vanguard** (Benimaru + Hakurou Tag Boss) | Full **Ogre Retainer Assists**, `Tempest Cutter`, `Cyclone Slash`, `Black Flame` |
| **06** | **Marshland Alliance** | Ep 11–12 | `85 min` | 8 | **Treyni**, **Gabiru**, Soka, Abiru, Souei, Gelmud | **Gabiru Duel** (Parry Showcase), **Gelmud** | **Jura Forest Alliance**, `Web Trap`, `Venom Web`, `Thunder Dash` |
| **07** | **The Orc Disaster** | Ep 13–14 | `95 min` | 7 | Benimaru, Shion, Ranga, Souei, Geld, Gelmud -> **Orc Disaster** | **Orc General**, **Orc Disaster (Geld)** (4-phase) | **Predator -> Gluttony Evolution**, High Orc Peace Treaty, **Geld Assist** |
| **08** | **Birth of Tempest & Sword King** | Ep 15–16 | `65 min` | 6 | Gazel, Vesta, Rigurd, Kaijin, Benimaru, Shuna, Kurobe | **King Gazel Dwargo** (Honor 1v1 Parry Duel) | **Jura Tempest Federation**, `Heron Counter`, City Tier 3 |
| **09** | **Tyrant of Destruction (Milim)** | Ep 16–18 | `70 min` | 6 | **Milim Nava**, Phobio, Youm, Shion, Ranga | **Milim Nava** (*Survive + Parry + Honey Gambit!*) | **Demon Lord Friendship Pact**, `Honey` item, Youm arc |
| **10** | **Calamity of the Sky (Charybdis)** | Ep 18–20 | `80 min` | 6 | **Milim**, **Phobio**, **Treyni**, Benimaru, Ranga, Youm | **Megalodon Wave** -> **Charybdis** (Multi-part Wing/Core Boss!) | `Ultraspeed Regen`, `Magic Interference` resist, Karion Pact |
| **11** | **Shizu's Wish — Engrasia & Spirits** | Ep 20–24 | `110 min` | 9 | **Yuuki**, **Fuze**, **Kenya**, **Gale**, **Ryota**, **Alice**, **Chloe**, **Ramiris**, **Beretta** | **Class S Sparring**, **Beretta Guardian**, **Elemental Colossus** | Superior Spirits bonded, **Chloe's Mask hook**, **Season 1 Finale + NG+** |

**Canon Lock Rule:** No character may appear earlier than their debut Act (e.g., ZERO Shuna, Gobta, Direwolves, or Human Form in Act 01).

### Existing Assets Ready (`unity/TempestOrigins/Assets/Resources/`)
- **21 painted portraits (`512x512`):** `benimaru`, `gabiru`, `gazel`, `geld_orc`, `gelmud`, `gobta`, `great_sage`, `hakurou`, `ifrit`, `kaijin`, `kurobe`, `ranga`, `rigurd`, `rimuru_human`, `rimuru_slime`, `shion`, `shizu`, `shuna`, `souei`, `treyni`, `veldora`.
- **13 new Season 1 portraits needed:** `milim`, `ramiris`, `beretta`, `vesta`, `youm`, `phobio`, `yuuki`, `fuze`, `kenya`, `gale`, `ryota`, `alice`, `chloe`.
- **7 environment PNGs ready:** `modern_world`, `cave_entry`, `cave_pool`, `cave_depths`, `veldora_chamber`, `serpent_pit`, `tempest_square`.
- **15 pixel sprites (+ `*_n.png` normals) ready:** `rimuru_slime`, `rimuru_human`, `shuna`, `gobta`, `benimaru`, `direwolf`, `goblin_scout`, `ifrit`, `ember_wisp`, `amber_beetle`, `cave_spider`, `crystal_stalker`, `black_serpent`, `orc_disaster`, `veldora_dragon`.
- **30 existing skills:** `Assets/Resources/Data/skills.json`.
- **47-node starter skill tree:** `Assets/Resources/Data/skill_tree.json` (8 branches, acyclic DAG, all 30 existing skill IDs included).

---

## 3. Genuine Main Menu (`MainMenu.unity`)

- **Boot Flow:** `Boot.unity` (persistent `GameKernel`, `AudioMixer`, `InputRouter`, Save Index) -> `MainMenu.unity`.
- **Visual Design:** Full uGUI + TextMeshPro layered parallax (deep night magicule particles, Jura/Cave silhouette, rotating golden `Unlimited Imprisonment` seal behind Rimuru reflecting highest unlocked Act, dark obsidian glass left-anchored rail).
- **Menu Items:** `Continue`, `New Game` (Difficulty + Slot), `Load Game` (3 Slots + `.bak` recovery badge), `Chapter Select` (unlocked Acts `00–11`), `Codex & Gallery` (Portraits, CGs, Lore, Boss Weaknesses), `Settings`, `Credits`, `Quit`.
- **Settings:** Display (Resolution, Window mode, VSync, FPS cap, Bloom), Audio (Master/BGM/SFX/Voice sliders + Mute), Gameplay (Difficulty `Story`/`Normal`/`Hard`/`Demon Lord`, **Auto-Parry Assist** `Off`/`Generous +80ms`/`Auto-Block`, Screen Shake, Damage Numbers), Accessibility (Subtitle scale, High-contrast box, Reduced motion, Colorblind telegraph shapes), full Input System rebinding.

---

## 4. Anime Conversation Stage & Art Pipeline

- **Dual-portrait framing:** Left & Right `768x768` transparent RGBA anime portraits (plus centered holographic hexagonal frame for `great_sage`).
- **Expression sets (`6–8` per main character):** `neutral`, `smile`, `smug_laugh`, `determined`, `shocked`, `angry`, `sad_worried`, `thinking` (+ masked/unmasked for Shizu & Rimuru Human).
- **Active speaker spotlight:** Speaker `100%` bright + `1.03x` scale + front layer; listener `58%` dim + `0.96x`.
- **Micro-animations:** Idle cosine breathe, `hop`, `shake`, `recoil`, `slump`, `slide_in`, `fade_out`, subtle room-matching rim tint.
- **QoL:** Typewriter + per-character synth voice blips, Backlog `[L]`, Auto-Advance `[A]`, Skip Read `[Ctrl]`, Hide UI `[H]`, `12–16` 16:9 Event CGs.
- **Art bible:** Clean dark-plum lineart (`#1a1728`), two-tone + rim anime cel-shading, expressive specular anime eyes, transparent background (no dark rectangle boxes), zero floating artifacts/text.

---

## 5. Hybrid Combat Architecture

- **Field ARPG (`WorldStage.unity`):** Fast seamless in-world real-time exploration combat for regular patrols (zero screen transition, 8-dir move, dodge i-frames, 3-hit combo, hold-heavy, fresh-press parry, weaken `<=35%` + Predator devour, elemental decals).
- **JRPG Boss Battle (`BossBattle.unity`):** Dramatic **`0.5s` golden hex-seal / slash wipe transition** (*Expedition 33* / *Octopath* style) into a dedicated side-view HD-2D choice-based arena with a **thematically matching arena backdrop** (so it feels like the exact room framed cinematically) for **all 14+ bosses**:
  - **Turn/ATB Timeline (Top):** Next 8 turns; `BREAK` pushes boss turn back.
  - **Command Deck (Bottom-Left):** `Attack` (Timed Hit ring `+25%` dmg), `Skills` (6-slot loadout w/ `WEAK!` + synergy preview), `Predator / Analyze` (Great Sage free scan or Devour weakened/ultimate), `Items` (incl. `Honey` for Milim), `Guard / Focus` (`+12% MP`, wider parry window), `Party Assist` (`0–3` pips), `Form / Stance` (Slime vs Human quick-shift after Act 04).
  - **Active Parry / Dodge Timing Rings (Centerpiece):**
    - **Gold Diamond (`Shift` / `LB`):** Perfect Parry `±95ms` = `0` dmg + Counter-Strike + `+1–2` Shield Break + `+12 MP` + `90ms` hitstop! Good Guard `±190ms` = reduced dmg.
    - **Cyan Triangle (`Space` / `B`):** Perfect Dodge `±105ms` = `0` dmg + `+15%` next-turn Attack Boost!
    - **Crimson Hex:** Unblockable Cataclysm — must Break shields, cast `Barrier`, or absorb via `Predator`.
  - **Multi-hit chains:** Rhythmic `2–5` hit boss strings with distinct windup audio chimes.
  - **Break Shields:** `3–10` elemental/weapon shield pips; `0` = `BREAK!` (`1.6x` dmg, cancel charge, stagger 1–2 turns).
  - **Special Boss Scripts:** Ifrit clones + Flare Circle, Orc Disaster `Starved` clash + Gluttony choice, Gazel 4-beat honor parry duel, Milim survive + parry + `Honey` win, Charybdis multi-part Left/Right Wing + Core.

---

## 6. Branching Skill Tree (`skill_tree.json`)

8 radiating constellation branches centered on `Predator` & `Great Sage` (`47` starter nodes in `unity/TempestOrigins/Assets/Resources/Data/skill_tree.json`):
1. `predator` (`Predator -> Enhanced Absorption -> Mimicry: Human -> Corrosion -> Gluttony`)
2. `sage` (`Great Sage -> Magic Sense -> Weakness Scan -> Parallel Calculation -> Thought Acceleration`)
3. `water` (`Water Blade -> Acid Shot -> Water Pressure -> Water Burst -> Icicle Lance`)
4. `storm` (`Wind Cutter -> Wolf Charge -> Black Lightning -> Lightning Arc -> Thunder Dash -> Tempest Burst`)
5. `flame` (`Flame Guard -> Fire Bolt -> Thermal Fluctuation -> Flame Tornado -> Black Flame`)
6. `thread` (`Sticky Thread -> Poison Breath -> Steel Thread -> Razor Web Mastery -> Web Trap -> Venom Web`)
7. `martial` (`Body Slam -> Sword Slash -> Shadow Step -> Cyclone Slash -> Parry Riposte Mastery -> Tempest Cutter -> Heron Counter`)
8. `defense` (`Regeneration -> Stone Guard -> Healing Pulse -> Barrier -> Pain Null -> Recovery Shield -> Ultraspeed Regen`)

**Elemental Synergies (shared Field + Boss):**
- `Soaked + Lightning` = **STORM SHOCK** (`+25%`, chain bolt, `+1` Break)
- `Soaked + Ice` = **FLASH FREEZE** (stun, cancel windup)
- `Bound + Fire` = **IGNITE WEB** (`+35%` DoT, cracks 2 Fire shields)
- `Acid/Shred + Blade/Heavy` = **REND** (`-50%` armor ignore)
- `Poison + Wind` = **MIASMA SPREAD** (spreads poison AoE)

---

## 7. 12-Phase Implementation Roadmap

| Phase | Deliverable | Exit Gate |
|---|---|---|
| **P1** | `Boot.unity`, `GameKernel`, `SceneTransitionManager`, `SaveV3Envelope` (`v1->v2->v3`), Input System rebind scaffold | `dotnet test` green |
| **P2** | `MainMenu.unity` (uGUI parallax, 3 Save Slots, Chapter Select, Settings, Codex, Credits) | Zero `OnGUI` in menu |
| **P3** | Dual-portrait uGUI `DialogueStageUI` (spotlights, motion, Backlog `[L]`, Auto/Skip, Great Sage holo, voice blips) | Plays Act 00–01 dialogues |
| **P4** | Multi-expression `768x768` transparent anime portrait sets (+13 new Season 1 characters) | Visual audit + disk test |
| **P5** | `SkillTreeGraph.cs` + interactive uGUI Constellation UI (loads `skill_tree.json`, ranks `1->5`, 3 loadouts, respec) | DAG acyclicity + loadout tests |
| **P6** | `BossBattleEngine.cs` (pure C# ATB/Turn timeline, Break shields, Parry/Dodge timing math, Timed Hits, Assist, Form shift) | Deterministic xUnit boss suite |
| **P7** | `BossBattle.unity` (side-view HD-2D, collapsing Gold/Cyan/Crimson rings, Cinemachine zoom, hitstop, counter animations) | Playable Ifrit & Serpent |
| **P8** | Rebuild Acts 00–01 on `WorldStage.unity` + uGUI HUD + Skill Tree + tutorial JRPG Boss | Full Act 00–01 slice verified |
| **P9** | Build Acts 02–04 (Ranga, Dwargon + Vesta debate, Shizu + Ifrit 3-phase, **Human Form Unlock**) | Acts 02–04 playable |
| **P10** | Build Acts 05–07 (Ogres, Marsh, Gabiru, **Orc Disaster 4-phase**, **Predator -> Gluttony**) | Acts 05–07 playable |
| **P11** | Build Acts 08–11 (Gazel Duel, Milim Honey, Charybdis wings/core, Engrasia 5 students, Ramiris/Spirits, **S1 Finale**) | Full Ep 1–24 + NG+ |
| **P12** | Full audio themes (`10+`), balance, accessibility audit, `120+` xUnit tests, Win64 release build + Desktop shortcut | Zero `Player.log` errors, 60 FPS |
