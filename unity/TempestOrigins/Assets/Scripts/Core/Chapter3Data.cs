using System.Collections.Generic;

namespace TempestOrigins.Core
{
    /// <summary>
    /// Chapter 3 (Act 03: Armed Nation of Dwargon) multi-room campaign data:
    /// trade_road -> dwargon_gate (King Gazel / Vesta) -> dwargon_smithy (Kaijin)
    /// -> dwargon_mine (Magisteel ore + Armorsaurus JRPG BossBattle!).
    /// Pure C# 9 — zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter3Data
    {
        public static readonly string[] RoomOrder = { "trade_road", "dwargon_gate", "dwargon_smithy", "dwargon_mine" };

        public static readonly (float X, float Y) GazelPx = (520f, 256f);
        public static readonly (float X, float Y) KaijinPx = (384f, 256f);
        public static readonly (float X, float Y) Ore1Px = (300f, 180f);
        public static readonly (float X, float Y) Ore2Px = (420f, 340f);
        public static readonly (float X, float Y) BossSpotPx = (560f, 256f);

        public static readonly Dictionary<string, Chapter2Room> Rooms = new Dictionary<string, Chapter2Room>
        {
            ["trade_road"] = new Chapter2Room(
                "trade_road", "Great Jura Trade Road", "jura_path",
                string.Empty, "dwargon_gate", 768, 512,
                (112f, 256f), (-100f, -100f), (684f, 256f), (210f, 360f), (520f, 140f)),

            ["dwargon_gate"] = new Chapter2Room(
                "dwargon_gate", "Dwargon Gate Plaza", "dwargon_gate",
                "trade_road", "dwargon_smithy", 768, 512,
                (112f, 256f), (80f, 256f), (684f, 256f), (210f, 150f), (540f, 380f)),

            ["dwargon_smithy"] = new Chapter2Room(
                "dwargon_smithy", "Kaijin's Magisteel Smithy", "dwargon_smithy",
                "dwargon_gate", "dwargon_mine", 768, 512,
                (112f, 256f), (80f, 256f), (684f, 256f), (220f, 360f), (540f, 160f)),

            ["dwargon_mine"] = new Chapter2Room(
                "dwargon_mine", "Sealed Magisteel Mine", "cave_entry",
                "dwargon_smithy", string.Empty, 768, 512,
                (112f, 256f), (80f, 256f), (-100f, -100f), (200f, 360f), (420f, 140f))
        };

        public static string ObjectiveText(string roomId, ICollection<string> flags)
        {
            if (roomId == "trade_road")
                return "Follow the road east to Dwargon Gate";
            if (roomId == "dwargon_gate")
                return flags.Contains("c3_gate") ? "Continue east to Kaijin's Smithy" : "Speak with King Gazel's Court at the gate [E]";
            if (roomId == "dwargon_smithy")
                return flags.Contains("c3_kaijin") ? "Enter the Sealed Mine to the east" : "Talk to Master Smith Kaijin [E]";
            if (!flags.Contains("c3_ore"))
                return "Gather Magisteel Ore veins inside the mine [E]";
            if (!flags.Contains("c3_dwargon_arrived"))
                return "Defeat the Armorsaurus guardian [E]";
            return "Chapter 3 Complete! Advance to Act 04: Flame and Mask";
        }
    }
}
