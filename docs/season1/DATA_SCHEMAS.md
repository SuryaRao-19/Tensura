# Season 1 Data Schemas & C# Contracts

All pure data files live under `unity/TempestOrigins/Assets/Resources/Data/` and are consumed by pure C# 9 classes under `unity/TempestOrigins/Assets/Scripts/Core/`.
Follow the existing dual-serialization pattern (`#if UNITY_5_3_OR_NEWER` -> `Newtonsoft.Json`, else `System.Text.Json`) used in `SaveModel.cs` and `SkillCatalog.cs`.

---

## 1. `skill_tree.json` (Already Seeded — 47 Nodes, 8 Branches)
```json
{
  "version": 1,
  "branches": [
    { "id": "predator", "name": "Predator & Gluttony", "color": "#a855f7" }
  ],
  "nodes": [
    {
      "id": "gluttony_evolve",
      "name": "Gluttony",
      "skillId": "predator",
      "branch": "predator",
      "type": "evolution",
      "tier": 5,
      "pos": [0, -340],
      "requiresNodes": ["enhanced_absorption", "corrosion"],
      "requiresFlag": "c7_orc_disaster_defeated",
      "spCost": 3,
      "maxRank": 5,
      "mp": 0,
      "element": "void",
      "breakHits": 2,
      "synergyTags": ["devour", "gluttony", "restore"],
      "summary": "Evolves Predator into Gluttony. Massively boosts devour threshold, HP/MP restore, and allows consuming boss auras."
    }
  ]
}
```
**Invariants (verify in xUnit):**
- Every `requiresNodes` ID exists and graph is a strict **DAG** (zero cycles).
- Every `skillId` (when non-empty) exists in `skills.json`.
- `type` ∈ `{"unique", "active", "passive", "toggle", "evolution"}`.
- `maxRank` ∈ `[1, 5]`.

---

## 2. `SaveV3Envelope` (`Core/Save/SaveV3Envelope.cs`)
```csharp
public sealed class LoadoutPreset
{
    public string Name { get; set; } = "Default";
    public List<string> ActiveSkills { get; set; } = new List<string>();   // max 6
    public List<string> PassivePerks { get; set; } = new List<string>();   // max 3
    public List<string> PartyAssists { get; set; } = new List<string>();   // max 2
}

public sealed class SaveV3Envelope
{
    public int SchemaVersion { get; set; } = 3;
    public int SlotId { get; set; } = 1; // 1..3 (0 = autosave)
    public string SavedAtUtc { get; set; } = string.Empty;
    public int PlaytimeSeconds { get; set; }
    public string Difficulty { get; set; } = "Normal";
    public string ActId { get; set; } = "prologue";
    public string ZoneId { get; set; } = "modern_world";
    public string SpawnMarker { get; set; } = "E";
    public string Form { get; set; } = "slime";
    public bool HumanFormUnlocked { get; set; }
    public int StrongholdTier { get; set; } = 1;

    public HashSet<string> StoryFlags { get; set; } = new HashSet<string>();
    public HashSet<string> CrossingMemories { get; set; } = new HashSet<string>();
    public HashSet<string> CompletedQuests { get; set; } = new HashSet<string>();
    public HashSet<string> CollectedEchoes { get; set; } = new HashSet<string>();
    public HashSet<string> UnlockedCGs { get; set; } = new HashSet<string>();
    public HashSet<string> DiscoveredWeaknesses { get; set; } = new HashSet<string>();

    public Dictionary<string, int> SkillTreeRanks { get; set; } = new Dictionary<string, int>();
    public int ActiveLoadoutIndex { get; set; }
    public List<LoadoutPreset> Loadouts { get; set; } = new List<LoadoutPreset>();

    public List<string> PartyUnlocked { get; set; } = new List<string>();
    public Dictionary<string, int> PartyAffinity { get; set; } = new Dictionary<string, int>();
    public ProgressionData Progression { get; set; } = PlayerProgression.Initial();
}
```
**Migration rules:**
- `v1 -> v2`: Same as existing `SaveModel.MigrateToCurrent`.
- `v2 -> v3`: Copy `LastZoneId -> ZoneId`, `KnownSkills -> SkillTreeRanks[id] = 1`, `CompletedQuests`, `HumanFormUnlocked`, `Progression`; seed `Loadouts[0]` from first 6 known skills; infer `ActId` from `StoryBeatIndex` / `ZoneId`.
- Also support importing `chapter1_save.json` (`Chapter1SaveData`) cleanly into Slot 1 on first boot!

---

## 3. `bosses/<boss_id>.json` (JRPG Choice-Based Boss Schema)
```json
{
  "id": "ifrit",
  "name": "Ifrit — Superior Spirit of Flame",
  "act": "c4",
  "arenaBackdrop": "ifrit_arena",
  "sprite": "ifrit",
  "bgmTrack": "bgm_boss_flame",
  "maxHp": 1250,
  "shields": 6,
  "weaknesses": ["water", "ice", "pierce"],
  "resistances": ["fire"],
  "predatorThreshold": 0.18,
  "rewardSkill": "flame_tornado",
  "rewardXp": 360,
  "rewardCoins": 180,
  "rewardDrops": ["ifrit_ember"],
  "specialWinRule": "",
  "parts": [
    { "id": "core", "name": "Ifrit", "hpShare": 1.0, "shields": 6, "weaknesses": ["water", "ice"] }
  ],
  "phases": [
    {
      "phase": 1,
      "hpThreshold": 1.0,
      "onEnterDialogue": "",
      "attacks": [
        {
          "id": "flame_whip",
          "name": "Flame Whip",
          "ring": "parry_gold",
          "hits": [0.55, 0.92],
          "damage": 24,
          "element": "fire",
          "breakOnPerfectParry": 1,
          "telegraphCue": "sfx_flame_snap",
          "statusChance": 0.25,
          "statusApplied": "burn"
        }
      ]
    },
    {
      "phase": 2,
      "hpThreshold": 0.65,
      "onEnterDialogue": "c4_ifrit_phase2",
      "summons": ["ifrit_clone", "ifrit_clone"]
    },
    {
      "phase": 3,
      "hpThreshold": 0.30,
      "chargeAttack": "flare_circle",
      "chargeTurns": 3,
      "ring": "unblockable_hex",
      "counterHint": "Break shields or cast Barrier + Water Burst!"
    }
  ]
}
```
- `ring` ∈ `{"parry_gold", "dodge_cyan", "unblockable_hex"}`.
- `specialWinRule`: e.g. `"milim_honey"` (win by surviving 5 turns + parrying 3 hits + using `honey` item).
- `parts`: For multi-part bosses (e.g., `charybdis` has `left_wing`, `right_wing`, `scale_core`).

---

## 4. `dialogues/<act_id>.json` (Anime VN Stage Schema)
```json
{
  "actId": "c1",
  "conversations": [
    {
      "id": "c1_veldora_prison",
      "bgm": "bgm_veldora_seal",
      "cg": "",
      "nodes": [
        {
          "speaker": "Veldora",
          "portrait": "veldora",
          "expression": "determined",
          "side": "right",
          "motion": "shake_subtle",
          "voice": "veldora_low",
          "text": "Unlimited Imprisonment. A hero sealed me here three centuries ago. You may come closer. I cannot."
        },
        {
          "speaker": "Great Sage",
          "portrait": "great_sage",
          "expression": "neutral",
          "side": "center_holo",
          "motion": "pulse",
          "voice": "sage_chime",
          "text": "A second observer outside the barrier could analyze its structure in parallel."
        }
      ],
      "choices": [
        { "label": "A family", "setFlag": "c1_family", "nextId": "c1_naming_family" },
        { "label": "Two travelling companions", "setFlag": "", "nextId": "c1_naming_party" }
      ]
    }
  ]
}
```
- `side` ∈ `{"left", "right", "center_holo", "none"}`.
- `expression` ∈ `{"neutral", "smile", "smug_laugh", "determined", "shocked", "angry", "sad_worried", "thinking", "masked", "unmasked"}`.
- `motion` ∈ `{"none", "hop", "shake", "shake_subtle", "recoil", "slump", "slide_in", "fade_out", "pulse"}`.

---

## 5. `acts/<act_id>.json` & `zones/<zone_id>.json`
- **Act:** `id`, `index`, `title`, `episodes`, `entryZone`, `requiredPrevAct`, `canonAllowedCast[]`, `mainQuests[]`, `sideQuests[]`, `bossIds[]`, `unlocksHumanForm`, `unlocksGluttony`, `nextAct`.
- **Zone:** `id`, `actId`, `displayName`, `backdrop`, `bgm`, `lightColor`, `lightIntensity`, `pixelWidth`, `pixelHeight`, `plan[]` (exact ASCII collision convention from `Chapter1Room`), `exits[]`, `npcs[]`, `patrols[]`, `landmarks[]`, `shrines[]`, `echoStones[]`.
