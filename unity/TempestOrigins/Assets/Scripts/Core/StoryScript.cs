using System;
using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public sealed class StoryLine
    {
        public string Speaker { get; }
        public string PortraitKey { get; }
        public string Text { get; }

        public StoryLine(string speaker, string portraitKey, string text)
        {
            Speaker = speaker;
            PortraitKey = portraitKey;
            Text = text;
        }
    }

    public sealed class StoryBeat
    {
        public string Id { get; }
        public string ChapterId { get; }
        public string ChapterBanner { get; }
        public string ZoneId { get; }
        public string Objective { get; }
        public string RequiredBossKey { get; }
        public int RequiredKillsDelta { get; }
        public string GrantSkillId { get; }
        public bool UnlocksHumanForm { get; }
        public bool TriggersEpilogue { get; }
        public bool AutoBuildSmithy { get; }
        public bool GrantsVeldoraPact { get; }
        public IReadOnlyList<StoryLine> Lines { get; }
        public IReadOnlyList<string> Choices { get; }
        public IReadOnlyList<string> ChoiceReplies { get; }

        public StoryBeat(
            string id,
            string chapterId,
            string chapterBanner,
            string zoneId,
            string objective,
            IReadOnlyList<StoryLine> lines,
            string requiredBossKey = "",
            int requiredKillsDelta = 0,
            string grantSkillId = "",
            bool unlocksHumanForm = false,
            bool triggersEpilogue = false,
            bool autoBuildSmithy = false,
            bool grantsVeldoraPact = false,
            IReadOnlyList<string> choices = null,
            IReadOnlyList<string> choiceReplies = null)
        {
            Id = id;
            ChapterId = chapterId;
            ChapterBanner = chapterBanner;
            ZoneId = zoneId;
            Objective = objective;
            Lines = lines ?? Array.Empty<StoryLine>();
            RequiredBossKey = requiredBossKey ?? string.Empty;
            RequiredKillsDelta = requiredKillsDelta;
            GrantSkillId = grantSkillId ?? string.Empty;
            UnlocksHumanForm = unlocksHumanForm;
            TriggersEpilogue = triggersEpilogue;
            AutoBuildSmithy = autoBuildSmithy;
            GrantsVeldoraPact = grantsVeldoraPact;
            Choices = choices;
            ChoiceReplies = choiceReplies;
        }

        public bool HasDecision => Choices != null && Choices.Count >= 2 && ChoiceReplies != null && ChoiceReplies.Count >= 2;
    }

    /// <summary>
    /// Canonical Tempest Origins linear story script ported directly from
    /// game/chapter/second_life.gd, game/chapter/cave_story.gd, and game/journey/road.gd.
    /// Every portrait key maps to one of the 21 studio-painted portraits on disk.
    /// </summary>
    public static class StoryScript
    {
        public static readonly IReadOnlyList<StoryBeat> Beats = new[]
        {
            // PROLOGUE — SECOND LIFE
            new StoryBeat(
                "prologue_awake", "prologue", "PROLOGUE  ·  SECOND LIFE", "cave_entry",
                "Begin your new life as a slime",
                new[]
                {
                    new StoryLine("Rimuru", "rimuru_slime", "I bought two hot coffees by the crossing. Then a shout, a blade, and rain ticking against the lid of a cup..."),
                    new StoryLine("Rimuru", "rimuru_slime", "No light. No breathing. Just cold stone beneath me—my whole body folds around it and springs back."),
                    new StoryLine("Great Sage", "great_sage", "Analysis complete. Your new body is a slime. Unique Skills Predator and Great Sage are active."),
                    new StoryLine("Rimuru", "rimuru_slime", "So I'm starting over in the dark. And that faint heartbeat beneath the dripping? Let's follow it."),
                    new StoryLine("Great Sage", "great_sage", "Stored water can be expelled under pressure. Water Blade [1] is available.")
                }),

            // CHAPTER 1 — STORM DRAGON CAVE
            new StoryBeat(
                "c1_entry", "c1", "01  ·  STORM DRAGON CAVE", "sanctuary",
                "Clear the cavern guardian to push deeper",
                new[]
                {
                    new StoryLine("Rimuru", "rimuru_slime", "Every ripple in this pool flows the wrong way. Even the water wants to know what waits at the bottom."),
                    new StoryLine("Great Sage", "great_sage", "Move with WASD, dodge with Space, slash with J, parry with Shift. Defeat the cavern foe to advance.")
                },
                requiredKillsDelta: 1),

            new StoryBeat(
                "c1_depths", "c1", "01  ·  STORM DRAGON CAVE", "cave_depths",
                "Subdue the Black Serpent guarding the depths",
                new[]
                {
                    new StoryLine("Rimuru", "rimuru_slime", "Silk and venom along the walls. Something coiled just moved in the dark."),
                    new StoryLine("Great Sage", "great_sage", "Black Serpent detected. Fire and Lightning deal bonus damage. Watch for expanding attack rings.")
                },
                requiredBossKey: "black_serpent"),

            new StoryBeat(
                "c1_veldora", "c1", "01  ·  STORM DRAGON CAVE", "veldora_chamber",
                "Swear the naming pact with Veldora",
                new[]
                {
                    new StoryLine("Veldora", "veldora", "I am Veldora, the Storm Dragon! Sealed inside Unlimited Imprisonment for three centuries. You may come closer—I cannot."),
                    new StoryLine("Rimuru", "rimuru_slime", "It'd be easier if I had a friend here. What about sharing a name—Veldora Tempest and Rimuru Tempest?"),
                    new StoryLine("Veldora", "veldora", "Kuahaha! Splendid! Take me inside Predator, Rimuru—when we meet again, show me the sky!"),
                    new StoryLine("Great Sage", "great_sage", "Veldora and Unlimited Imprisonment stored. Analysis in progress.")
                },
                grantsVeldoraPact: true),

            // CHAPTER 2 — FOREST ALLIES
            new StoryBeat(
                "c2_appeal", "c2", "02  ·  FOREST ALLIES", "tempest_square",
                "Speak with Rigurd and defend the clearing",
                new[]
                {
                    new StoryLine("Rigurd", "rigurd", "Great slime—please, lend us your strength! Without Veldora's aura, the direwolf pack marches on our village."),
                    new StoryLine("Gobta", "gobta", "Wait, we're really asking a slime?! ...Actually, he looks way tougher than me.")
                },
                choices: new[] { "Ask about the missing scouts", "Ask who needs shelter first" },
                choiceReplies: new[]
                {
                    "Rigurd: Our scouts saw tracks avoiding a nest—the wolves move out of hunger as much as pride.",
                    "Rigurd: The children and elders shelter near the square. One strong fence will hold the night."
                }),

            new StoryBeat(
                "c2_pack", "c2", "02  ·  FOREST ALLIES", "cave_entry",
                "Stop the Jura scouting pack (2 foes)",
                new[]
                {
                    new StoryLine("Ranga", "ranga", "My lord—our pack bowed once you named me! I will shadow your steps through the storm."),
                    new StoryLine("Great Sage", "great_sage", "Skill acquired: Regeneration. Defeat the vanguard pack to secure the forest clearing.")
                },
                requiredKillsDelta: 2,
                grantSkillId: "regeneration"),

            // CHAPTER 3 — DWARGON
            new StoryBeat(
                "c3_dwargon", "c3", "03  ·  DWARGON", "tempest_square",
                "Hear Kaijin & King Gazel's verdict",
                new[]
                {
                    new StoryLine("Gazel Dwargo", "gazel", "An order for twenty blades fell due, and Kaijin struck a minister. Speak for your craftsman, Rimuru."),
                    new StoryLine("Kaijin", "kaijin", "I finished the order—and I hit him. If I must choose which to regret, I regret neither.")
                },
                autoBuildSmithy: true,
                grantSkillId: "wind_cutter",
                choices: new[] { "Describe the broken promise", "Stand by the craftsman's choice" },
                choiceReplies: new[]
                {
                    "Gazel nods slowly. Kaijin and his brothers depart peacefully—Tempest Forge rises in the square!",
                    "Gazel laughs solemnly. Your oath binds them well—Tempest Forge is now open in Tempest Square!"
                }),

            // CHAPTER 4 — FLAME AND MASK
            new StoryBeat(
                "c4_camp", "c4", "04  ·  FLAME AND MASK", "tempest_square",
                "Talk with Shizu by the camp embers",
                new[]
                {
                    new StoryLine("Shizu", "shizu", "The children I taught always fought over burnt rice. When the fire gets too loud, tell me about the world you left."),
                    new StoryLine("Great Sage", "great_sage", "High-ranking fire spirit detected within Shizu. Water Blade deals 1.45x damage against Ifrit.")
                },
                choices: new[] { "Tell her about the train", "Ask what she misses most" },
                choiceReplies: new[]
                {
                    "Shizu smiles softly. \"A morning train without ash... I wish I could have heard it again.\"",
                    "Shizu touches her mask. \"Just sitting beside people without fearing the flame inside me.\""
                }),

            new StoryBeat(
                "c4_ifrit", "c4", "04  ·  FLAME AND MASK", "serpent_pit",
                "Subdue Ifrit, Lord of Flame",
                new[]
                {
                    new StoryLine("Ifrit", "ifrit", "Water cuts deepest through flame. Meet me inside the ring without hesitation!")
                },
                requiredBossKey: "ifrit",
                grantSkillId: "fire_bolt"),

            new StoryBeat(
                "c4_farewell", "c4", "04  ·  FLAME AND MASK", "tempest_square",
                "Receive Shizu's mask & Human Form",
                new[]
                {
                    new StoryLine("Shizu", "shizu", "Thank you for carrying the rest of the journey with me. That mask kept a fire inside me—find a kinder use for it."),
                    new StoryLine("Great Sage", "great_sage", "Mimicry complete. Human Form [Q] unlocked (+10% Crit, +20% Parry window, +15% Katana speed).")
                },
                unlocksHumanForm: true,
                grantSkillId: "sword_slash"),

            // CHAPTER 5 — OGRE SURVIVORS
            new StoryBeat(
                "c5_names", "c5", "05  ·  OGRE SURVIVORS", "tempest_square",
                "Name the six kijin survivors",
                new[]
                {
                    new StoryLine("Benimaru", "benimaru", "Our village burned while I led the fallback. We mistook you for an enemy—now we ask for a place to stand."),
                    new StoryLine("Shuna", "shuna", "The tea is steeped and the looms are humming. Please give us names worth keeping."),
                    new StoryLine("Shion", "shion", "Leave the heavy shields to me—I'll cleave a straight road through any ambush!"),
                    new StoryLine("Souei", "souei", "Three scouts on the eastern ridge. Our blades are yours from the shadows."),
                    new StoryLine("Hakurou", "hakurou", "Breathe out, watch the shoulder, then counter. I will train your vanguard."),
                    new StoryLine("Kurobe", "kurobe", "Bring me clean ore and I'll forge magic-steel worthy of Tempest.")
                },
                grantSkillId: "lightning_arc",
                choices: new[] { "Offer them a lasting home", "Promise to listen and rebuild together" },
                choiceReplies: new[]
                {
                    "Benimaru kneels with quiet pride. \"Then our black flame answers Tempest!\" (+Lightning Arc)",
                    "Shuna bows gracefully. \"A promise kept is stronger than any wall.\" (+Lightning Arc)"
                }),

            // CHAPTER 6 — GATHERING STORM
            new StoryBeat(
                "c6_treyni", "c6", "06  ·  GATHERING STORM", "tempest_square",
                "Answer Treyni's warning about the Orc army",
                new[]
                {
                    new StoryLine("Treyni", "treyni", "The marsh keeps the forest alive. An army of starving orcs marches under a majin's command."),
                    new StoryLine("Gabiru", "gabiru", "Fear not! The great Gabiru has already scouted the eastern causeway!"),
                    new StoryLine("Gelmud", "gelmud", "Every pawn thinks itself the player until the board burns away...")
                },
                grantSkillId: "recovery_shield",
                choices: new[] { "Propose a shared watch with the marsh", "Lead the vanguard straight to the Orc Lord" },
                choiceReplies: new[]
                {
                    "Treyni smiles gently. \"The forest remembers kindness.\" (+Recovery Shield)",
                    "Gabiru salutes dramatically. \"Then we ride into history together!\" (+Recovery Shield)"
                }),

            // CHAPTER 7 — ORC DISASTER
            new StoryBeat(
                "c7_orc", "c7", "07  ·  ORC DISASTER", "serpent_pit",
                "Subdue Orc Disaster Geld",
                new[]
                {
                    new StoryLine("Geld", "geld_orc", "If my shoulders must bear their sin and hunger, then let me carry it to the end."),
                    new StoryLine("Great Sage", "great_sage", "Climax battle engaged. Acid, Flame, and Lightning pierce Geld's heavy armor.")
                },
                requiredBossKey: "orc_disaster"),

            // EPILOGUE — BIRTH OF TEMPEST
            new StoryBeat(
                "epilogue_council", "epilogue", "EPILOGUE  ·  BIRTH OF TEMPEST", "tempest_square",
                "Cast the founding vote for the Jura-Tempest Federation",
                new[]
                {
                    new StoryLine("Geld", "geld_orc", "Thank you... for letting me put the hunger down."),
                    new StoryLine("Rigurd", "rigurd", "The forest, the marsh, and the orc survivors wait together for your word, Lord Rimuru."),
                    new StoryLine("Veldora", "veldora", "Kuahaha! When I break free, expect a feast tall enough to touch the clouds!"),
                    new StoryLine("Rimuru", "rimuru_human", "Everyone has a seat at the table. Welcome to the Jura-Tempest Federation.")
                },
                triggersEpilogue: true,
                choices: new[] { "Begin with food for every child", "Begin with shelter for every family" },
                choiceReplies: new[]
                {
                    "Lanterns rise above Tempest Square as warm stew fills every bowl. The Federation is born!",
                    "Timber beams rise along the clearing as the first shared hearth glows bright. The Federation is born!"
                })
        };

        public static StoryBeat GetBeat(int index)
        {
            if (index < 0) return Beats[0];
            if (index >= Beats.Count) return Beats[Beats.Count - 1];
            return Beats[index];
        }

        public static bool IsComplete(int index) => index >= Beats.Count;
    }
}
