using System;
using System.Linq;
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

    public static class AnimePortraitCatalog
    {
        public const string ResourcePrefix = "AnimePortraits/";

        public static readonly IReadOnlyList<string> LegacyRoster = new[]
        {
            "rimuru_human", "rimuru_slime", "great_sage", "veldora", "shizu",
            "ranga", "gobta", "rigurd", "shuna", "benimaru", "shion", "souei",
            "hakurou", "kurobe", "kaijin", "gazel", "gabiru", "treyni",
            "ifrit", "gelmud", "geld_orc"
        };

        public static readonly IReadOnlyList<string> Roster = Array.AsReadOnly(LegacyRoster.Concat(new[] {
            "vesta", "milim", "phobio", "youm", "yuuki", "fuze", "kenya",
            "gale", "ryota", "alice", "chloe", "ramiris", "beretta"
        }).ToArray());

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
            [16] = "hakurou",
            [17] = "hakurou",
            [18] = "kurobe",
            [19] = "kurobe",
            [20] = "kaijin",
            [21] = "gazel",
            [22] = "gabiru",
            [23] = "treyni",
            [24] = "gelmud",
            [25] = "geld_orc",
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
                ResourcePrefix + "ifrit"),
            ["hakurou"] = new PortraitInfo(
                "hakurou", "Hakurou", "Kijin Sword Instructor",
                "Veteran blade master who trains Tempest's vanguard in crisp timing, footwork, and parries.",
                "\"A wasted step invites steel. Breathe out, watch the shoulder, then counter.\"",
                ResourcePrefix + "hakurou"),
            ["kurobe"] = new PortraitInfo(
                "kurobe", "Kurobe", "Master Swordsmith",
                "Quiet oni artisan whose magic-steel blades and shields carry the weight of every expedition.",
                "\"Good steel answers patience. Bring me clean ore and I'll forge a blade worthy of you.\"",
                ResourcePrefix + "kurobe"),
            ["kaijin"] = new PortraitInfo(
                "kaijin", "Kaijin", "Royal Dwarven Smith",
                "Master craftsman who left Dwargon to build Tempest's first workshop, kilns, and smithy.",
                "\"Every town needs a steady anvil and warm ale. Point me to the forge, boss!\"",
                ResourcePrefix + "kaijin"),
            ["gazel"] = new PortraitInfo(
                "gazel", "Gazel Dwargo", "King of Dwargon",
                "Sovereign warrior-king of the Armed Nation who judges leaders by the oath behind their blade.",
                "\"Measure your strength before speaking of peace, slime. Show me your resolve.\"",
                ResourcePrefix + "gazel"),
            ["gabiru"] = new PortraitInfo(
                "gabiru", "Gabiru", "Lizardman Vanguard",
                "Dramatic but fiercely loyal marsh warrior who leads scouting flights and trident charges.",
                "\"Fear not! The great Gabiru has already scouted the eastern causeway!\"",
                ResourcePrefix + "gabiru"),
            ["treyni"] = new PortraitInfo(
                "treyni", "Treyni", "Dryad Guardian",
                "Keeper of the Great Jura Forest who watches over the balance between monsters, travelers, and shrines.",
                "\"The forest remembers kindness. Protect these glades, and the roots will shelter you.\"",
                ResourcePrefix + "treyni"),
            ["gelmud"] = new PortraitInfo(
                "gelmud", "Gelmud", "Majin Envoy",
                "Calculating schemer pulling strings behind the orc march to manufacture a demon lord.",
                "\"Every pawn thinks itself the player until the board burns away.\"",
                ResourcePrefix + "gelmud"),
            ["geld_orc"] = new PortraitInfo(
                "geld_orc", "Geld", "Orc Lord of Burden",
                "Weary commander carrying his starving people's hunger into a ruinous war across the marsh.",
                "\"If my shoulders must bear their sin and hunger, then let me carry it to the end.\"",
                ResourcePrefix + "geld_orc"),
            ["vesta"] = new PortraitInfo(
                "vesta", "Vesta", "Minister of Dwargon",
                "A court official whose rivalry with Kaijin has followed them from the workshop to the throne room.",
                "\"Ask him who signed off on the first prototype.\"",
                ResourcePrefix + "vesta"),
            ["milim"] = new PortraitInfo(
                "milim", "Milim Nava", "Destroyer",
                "A visiting Demon Lord with devastating strength and a keen interest in whatever Rimuru is hiding in that jar.",
                "\"You can’t just say it’s the best in the forest. Let me taste it!\"",
                ResourcePrefix + "milim"),
            ["phobio"] = new PortraitInfo(
                "phobio", "Phobio", "Black Leopard Fang",
                "A proud Beastketeer serving the Beast Master Carrion. A single insult can turn his mission into a duel.",
                "\"I came here carrying my lord’s name.\"",
                ResourcePrefix + "phobio"),
            ["youm"] = new PortraitInfo(
                "youm", "Youm", "Mercenary Captain",
                "A frank swordsman leading a band of mercenaries into Jura to learn what became of the Orc Lord.",
                "\"Heroes need supper too. Who’s cooking?\"",
                ResourcePrefix + "youm"),
            ["yuuki"] = new PortraitInfo(
                "yuuki", "Yuuki Kagurazaka", "Grandmaster of the Free Guild",
                "Shizu’s former student now heads the Free Guild. Memories of a world beyond this one give him and Rimuru a common language.",
                "\"You remember that series? Tell me how the last volume ends!\"",
                ResourcePrefix + "yuuki"),
            ["fuze"] = new PortraitInfo(
                "fuze", "Fuze", "Blumund Guildmaster",
                "The cautious head of Blumund’s Free Guild branch. He checks the stories that come back from Jura against his own reports.",
                "\"Start with what you saw for yourself.\"",
                ResourcePrefix + "fuze"),
            ["kenya"] = new PortraitInfo(
                "kenya", "Kenya Misaki", "Class S · Swordsman",
                "A spirited student at the Freedom Academy who measures a new teacher by the strength of their sword arm.",
                "\"I’ll take the first round!\"",
                ResourcePrefix + "kenya"),
            ["gale"] = new PortraitInfo(
                "gale", "Gale Gibson", "Class S · Protector",
                "The eldest of Shizu’s five students. He keeps an eye on the others even when the lesson turns into a brawl.",
                "\"Everyone here? Good. We go together.\"",
                ResourcePrefix + "gale"),
            ["ryota"] = new PortraitInfo(
                "ryota", "Ryota Sekiguchi", "Class S · Brawler",
                "A soft-spoken student who worries about losing control of his strength during sparring.",
                "\"Will you stop me if I go too far?\"",
                ResourcePrefix + "ryota"),
            ["alice"] = new PortraitInfo(
                "alice", "Alice Rondo", "Class S · Puppeteer",
                "Alice can turn a favourite toy into an ally. Even her stuffed bear has a part to play in class.",
                "\"He’s small enough to hide behind your boots.\"",
                ResourcePrefix + "alice"),
            ["chloe"] = new PortraitInfo(
                "chloe", "Chloe Aubert", "Class S · Otherworlder",
                "A quiet student who misses Shizu and watches her new teacher with particular care.",
                "\"Could you tell us another story about her?\"",
                ResourcePrefix + "chloe"),
            ["ramiris"] = new PortraitInfo(
                "ramiris", "Ramiris", "Fairy Queen",
                "The tiny ruler of the Dwelling of Spirits takes great pride in her labyrinth and its guardians.",
                "\"Did you see that turn? I designed it myself!\"",
                ResourcePrefix + "ramiris"),
            ["beretta"] = new PortraitInfo(
                "beretta", "Beretta", "Doll Guardian",
                "A summoned demon inhabiting an artificial body, bound by an oath of service to Ramiris.",
                "\"I shall see to the safety of this dwelling.\"",
                ResourcePrefix + "beretta")
        };

        public static readonly IReadOnlyList<string> PendingRoster = Array.Empty<string>();
        private static readonly IReadOnlyList<string> Neutral = Array.AsReadOnly(new[] { "neutral" });
        private static readonly IReadOnlyList<string> Moods = Array.AsReadOnly(new[] {
            "neutral", "smile", "smug_laugh", "determined", "shocked", "angry", "sad_worried", "thinking"
        });
        private static readonly IReadOnlyList<string> WithMask =
            Array.AsReadOnly(Moods.Concat(new[] { "masked" }).ToArray());

        public static IReadOnlyList<string> ExpressionsFor(string key) => key switch
        {
            "shizu" or "rimuru_human" => WithMask,
            "rimuru_slime" or "veldora" or "great_sage" or "ifrit" or "benimaru" or
            "shuna" or "shion" or "milim" or "ramiris" => Moods,
            _ => key != null && Entries.ContainsKey(key) ? Neutral : Array.Empty<string>()
        };

        public static bool ValidExpression(string key, string expression) =>
            Moods.Contains(expression) || ((expression == "masked" || expression == "unmasked") &&
                (key == "shizu" || key == "rimuru_human"));

        public static string Label(string expression) => expression == "sad_worried"
            ? "Sad / worried" : char.ToUpperInvariant(expression[0]) + expression.Substring(1).Replace('_', ' ');

        // Only canonical keys and allowlisted expression names can enter a Resources path.
        // Unmasked is the base pose. The original flat paintings remain a last resort.
        public static T LoadExpression<T>(string key, string expression, Func<string, T> load, out string badge)
            where T : class
        {
            badge = "";
            if (key == null || !Entries.TryGetValue(key, out var info)) return null;
            if (expression != "neutral" && expression != "unmasked" && ValidExpression(key, expression))
            {
                var exact = load(info.ResourcePath + "/" + expression);
                if (exact != null) return exact;
                badge = Label(expression);
            }
            var fallback = load(info.ResourcePath + "/neutral") ?? load(info.ResourcePath);
            if (fallback == null) badge = "";
            return fallback;
        }

        public static string KeyFor(string speaker, int studyId = -1)
        {
            if (studyId >= 0 && StudyMap.TryGetValue(studyId, out var mapped))
                return mapped;

            string low = (speaker ?? string.Empty).Trim().ToLowerInvariant();
            if (Entries.ContainsKey(low)) return low;
            foreach (var entry in Entries.Values)
                if (entry.Key != "rimuru_slime" && string.Equals(entry.Name, low, StringComparison.OrdinalIgnoreCase))
                    return entry.Key;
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
            if (low.Contains("hakurou")) return "hakurou";
            if (low.Contains("kurobe")) return "kurobe";
            if (low.Contains("kaijin")) return "kaijin";
            if (low.Contains("gazel")) return "gazel";
            if (low.Contains("gabiru")) return "gabiru";
            if (low.Contains("treyni")) return "treyni";
            if (low.Contains("gelmud")) return "gelmud";
            if (low.Contains("geld") || low.Contains("orc")) return "geld_orc";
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
