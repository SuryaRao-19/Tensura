using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public sealed class PortraitInfo
    {
        public string Key { get; }
        public string Name { get; }
        public string Role { get; }
        public string Description { get; }
        public string Quote { get; }
        public string ResourcePath { get; }

        public PortraitInfo(string key, string name, string role, string description, string quote, string resourcePath)
        {
            Key = key;
            Name = name;
            Role = role;
            Description = description;
            Quote = quote;
            ResourcePath = resourcePath;
        }
    }

    /// <summary>
    /// Pure C# portrait metadata mirroring game/ui/anime_portraits.gd.
    /// All 13 bust portraits live under Assets/Resources/AnimePortraits/&lt;key&gt;.png.
    /// </summary>
    public static class AnimePortraitCatalog
    {
        public const string ResourcePrefix = "AnimePortraits/";

        public static readonly IReadOnlyList<string> Roster = new[]
        {
            "rimuru_human", "rimuru_slime", "great_sage", "veldora", "shizu",
            "ranga", "gobta", "rigurd", "shuna", "benimaru", "shion", "souei", "ifrit"
        };

        public static readonly IReadOnlyDictionary<int, string> StudyMap = new Dictionary<int, string>
        {
            [0] = "rimuru_slime",
            [1] = "rimuru_human",
            [2] = "veldora",
            [3] = "shizu",
            [4] = "ranga",
            [5] = "gobta",
            [6] = "rigurd",
            [7] = "rigurd",
            [8] = "benimaru",
            [9] = "benimaru",
            [10] = "shuna",
            [11] = "shuna",
            [12] = "shion",
            [13] = "shion",
            [14] = "souei",
            [15] = "souei",
            [28] = "ifrit"
        };

        public static readonly IReadOnlyDictionary<string, PortraitInfo> Entries = new Dictionary<string, PortraitInfo>
        {
            ["rimuru_slime"] = new PortraitInfo(
                "rimuru_slime", "Rimuru", "Slime of Tempest",
                "Born in the Storm Dragon's cave. High magic resist and +25% Gluttony absorption.",
                "\"I started as a tiny blue slime in the dark—now I have a town worth protecting.\"",
                ResourcePrefix + "rimuru_slime"),
            ["rimuru_human"] = new PortraitInfo(
                "rimuru_human", "Rimuru", "Tempest Sovereign",
                "Human form carrying Shizu's mask. Faster katana combos, wider parry window & +10% crit.",
                "\"Keeping Shizu's mask reminds me why Tempest stays open to everyone.\"",
                ResourcePrefix + "rimuru_human"),
            ["great_sage"] = new PortraitInfo(
                "great_sage", "Great Sage", "Unique Skill",
                "Analytical voice guiding synthesis, enemy weaknesses, elemental combos, and skill rank-ups.",
                "\"Notice: Continuous melee strikes accelerate magicule recovery and skill synergy.\"",
                ResourcePrefix + "great_sage"),
            ["veldora"] = new PortraitInfo(
                "veldora", "Veldora", "Storm Dragon",
                "First friend and namesake of Tempest, sealed inside Unlimited Imprisonment for three centuries.",
                "\"Kuahaha! When we meet beneath the open sky, I expect a grand feast, Rimuru!\"",
                ResourcePrefix + "veldora"),
            ["shizu"] = new PortraitInfo(
                "shizu", "Shizu", "Conqueror of Flames",
                "Traveler who entrusted her mask, her memories, and her wish for the children to Rimuru.",
                "\"Thank you for carrying the rest of the journey with me.\"",
                ResourcePrefix + "shizu"),
            ["ranga"] = new PortraitInfo(
                "ranga", "Ranga", "Star Wolf Leader",
                "Swift vanguard of the Tempest pack. Strikes with storm wind and shadows his master's steps.",
                "\"Call once from the shadows, my lord—the storm always answers.\"",
                ResourcePrefix + "ranga"),
            ["gobta"] = new PortraitInfo(
                "gobta", "Gobta", "Wolf Rider Captain",
                "Cheerful scout with uncanny survival instincts and a knack for finding shortcuts and loot.",
                "\"Wait, I survived training with Hakurou?! Nobody tell him I hid behind the bridge!\"",
                ResourcePrefix + "gobta"),
            ["rigurd"] = new PortraitInfo(
                "rigurd", "Rigurd", "Goblin King",
                "Steward of Tempest who turned a fragile village clearing into a thriving federation hub.",
                "\"Every timber beam and lantern in Tempest stands because you believed in us.\"",
                ResourcePrefix + "rigurd"),
            ["shuna"] = new PortraitInfo(
                "shuna", "Shuna", "Kijin Shrine Maiden",
                "Graceful apothecary, weaver, and healer keeping Tempest's hearths and morale steady.",
                "\"The tea is steeped and the infirmary salves are stocked. Please come back safely.\"",
                ResourcePrefix + "shuna"),
            ["benimaru"] = new PortraitInfo(
                "benimaru", "Benimaru", "Kijin Commander",
                "Proud tactician wielding black flame and leading the vanguard across the Jura Forest.",
                "\"Read the flame before drawing steel. Our vanguard never steps back.\"",
                ResourcePrefix + "benimaru"),
            ["shion"] = new PortraitInfo(
                "shion", "Shion", "First Secretary",
                "Fierce bodyguard whose loyalty and heavy greatsword shatter enemy guards.",
                "\"Leave the heavy shields to me—I'll cleave a straight road through any ambush!\"",
                ResourcePrefix + "shion"),
            ["souei"] = new PortraitInfo(
                "souei", "Souei", "Shadow Commander",
                "Silent shinobi scout whose steel threads and shadow clones watch every road to Tempest.",
                "\"Three scouts on the eastern ridge, two torches behind the ruins. The road is clear.\"",
                ResourcePrefix + "souei"),
            ["ifrit"] = new PortraitInfo(
                "ifrit", "Ifrit", "Lord of Flame",
                "Blazing high spirit bound to Shizu. Weak to Water Blade; telegraphs sweeping eruption rings.",
                "\"Water cuts deepest through flame. Meet me inside the ring without hesitation.\"",
                ResourcePrefix + "ifrit")
        };

        /// <summary>
        /// Pending portraits once image-gen quota resets. Used for graceful fallback UI.
        /// </summary>
        public static readonly IReadOnlyList<string> PendingRoster = new[]
        {
            "hakurou", "kurobe", "kaijin", "gazel", "gabiru", "treyni", "gelmud", "geld_orc"
        };

        public static string KeyFor(string speaker, int studyId = -1)
        {
            if (studyId >= 0 && StudyMap.TryGetValue(studyId, out var mapped))
                return mapped;

            string low = (speaker ?? string.Empty).ToLowerInvariant();
            if (low.Contains("great sage") || low.Contains("sage")) return "great_sage";
            if (low.Contains("veldora")) return "veldora";
            if (low.Contains("shizu")) return "shizu";
            if (low.Contains("ranga")) return "ranga";
            if (low.Contains("gobta")) return "gobta";
            if (low.Contains("rigurd")) return "rigurd";
            if (low.Contains("shuna")) return "shuna";
            if (low.Contains("benimaru")) return "benimaru";
            if (low.Contains("shion")) return "shion";
            if (low.Contains("souei")) return "souei";
            if (low.Contains("ifrit")) return "ifrit";
            if (low.Contains("rimuru") || low == "slime")
                return (studyId == 0 || low.Contains("slime")) ? "rimuru_slime" : "rimuru_human";

            return string.Empty;
        }

        public static PortraitInfo ResolveInfo(string speakerOrKey, int studyId = -1)
        {
            if (!string.IsNullOrEmpty(speakerOrKey) && Entries.TryGetValue(speakerOrKey, out var direct))
                return direct;
            string key = KeyFor(speakerOrKey, studyId);
            return (!string.IsNullOrEmpty(key) && Entries.TryGetValue(key, out var resolved)) ? resolved : null;
        }
    }
}
