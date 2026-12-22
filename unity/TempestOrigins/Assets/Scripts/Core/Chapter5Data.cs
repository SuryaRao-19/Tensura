using System.Collections.Generic;

namespace TempestOrigins.Core
{
    /// <summary>
    /// Chapter 5 (Act 05: Six Ogre Survivors) multi-room campaign data:
    /// ogre_ruins (Benimaru/Shuna/Kurobe aftermath) -> misty_clearing (Souei/Shion ambush watch)
    /// -> training_ground (Hakurou + Ogre Vanguard JRPG BossBattle -> Stronghold Tier 3 + 5 Party Assists!).
    /// Pure C# 9 — zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter5Data
    {
        public static readonly string[] RoomOrder = { "ogre_ruins", "misty_clearing", "training_ground" };

        public static readonly (float X, float Y) BenimaruRuinsPx = (390f, 224f);
        public static readonly (float X, float Y) ShunaRuinsPx = (312f, 250f);
        public static readonly (float X, float Y) KurobeRuinsPx = (468f, 260f);
        public static readonly (float X, float Y) SoueiPx = (355f, 210f);
        public static readonly (float X, float Y) ShionPx = (450f, 290f);
        public static readonly (float X, float Y) HakurouSpotPx = (446f, 238f);
        public static readonly (float X, float Y) VanguardSpotPx = (544f, 262f);

        public static readonly Dictionary<string, Chapter2Room> Rooms = new Dictionary<string, Chapter2Room>
        {
            ["ogre_ruins"] = new Chapter2Room(
                "ogre_ruins", "Smoldering Ogre Ruins", "ogre_ruins",
                string.Empty, "misty_clearing", 768, 512,
                (112f, 256f), (-100f, -100f), (684f, 256f), (210f, 360f), (540f, 142f)),

            ["misty_clearing"] = new Chapter2Room(
                "misty_clearing", "Misty Jura Clearing", "jura_path",
                "ogre_ruins", "training_ground", 768, 512,
                (112f, 256f), (80f, 256f), (684f, 256f), (210f, 150f), (560f, 370f)),

            ["training_ground"] = new Chapter2Room(
                "training_ground", "Tempest Courtyard Arena", "training_ground",
                "misty_clearing", string.Empty, 768, 512,
                (112f, 256f), (80f, 256f), (-100f, -100f), (200f, 360f), (420f, 140f))
        };

        public static string ObjectiveText(string roomId, ICollection<string> flags)
        {
            if (roomId == "ogre_ruins")
                return flags.Contains("c5_ogre_talk")
                    ? "Follow the tracks east into the Misty Clearing"
                    : "Approach the six Ogre survivors in the ruins [E]";
            if (roomId == "misty_clearing")
                return flags.Contains("c5_ambush_seen")
                    ? "Proceed east to the Tempest Courtyard Arena"
                    : "Speak with Souei & Shion watching the mist [E]";
            if (!flags.Contains("c5_ogre_pact"))
                return "Face Benimaru & Hakurou — Ogre Vanguard [E]";
            return "Allies Recruited & Stronghold Tier 3! Continue to Act 06";
        }
    }
}
