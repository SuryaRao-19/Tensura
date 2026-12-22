using System.Collections.Generic;

namespace TempestOrigins.Core
{
    /// <summary>
    /// Chapter 7 (Act 07: The Orc Disaster) multi-room campaign data:
    /// marsh_frontline (Allied staging: Benimaru, Shion, Ranga) -> orc_march (Orc Scout skirmish)
    /// -> orc_battlefield (Gelmud + Orc Disaster 3-Phase BossBattle -> Predator -> Gluttony evolution!).
    /// Pure C# 9 — zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter7Data
    {
        public static readonly string[] RoomOrder = { "marsh_frontline", "orc_march", "orc_battlefield" };

        public static readonly (float X, float Y) BenimaruPx = (368f, 224f);
        public static readonly (float X, float Y) ShionPx = (310f, 286f);
        public static readonly (float X, float Y) RangaPx = (448f, 266f);
        public static readonly (float X, float Y) GelmudPx = (430f, 198f);
        public static readonly (float X, float Y) OrcDisasterSpotPx = (520f, 256f);

        public static readonly Dictionary<string, Chapter2Room> Rooms = new Dictionary<string, Chapter2Room>
        {
            ["marsh_frontline"] = new Chapter2Room(
                "marsh_frontline", "Jura Allied Frontline", "marsh_frontline",
                string.Empty, "orc_march", 768, 512,
                (112f, 256f), (-100f, -100f), (684f, 256f), (210f, 340f), (520f, 150f)),

            ["orc_march"] = new Chapter2Room(
                "orc_march", "Scorched Orc War-Road", "orc_march",
                "marsh_frontline", "orc_battlefield", 768, 512,
                (112f, 256f), (80f, 256f), (684f, 256f), (210f, 150f), (560f, 370f)),

            ["orc_battlefield"] = new Chapter2Room(
                "orc_battlefield", "Crater of the Starved", "orc_battlefield",
                "orc_march", string.Empty, 768, 512,
                (112f, 256f), (80f, 256f), (-100f, -100f), (200f, 360f), (420f, 140f))
        };

        public static string ObjectiveText(string roomId, ICollection<string> flags)
        {
            if (roomId == "marsh_frontline")
                return flags.Contains("c7_rally")
                    ? "Push east along the Scorched Orc War-Road"
                    : "Rally with Benimaru, Shion & Ranga [E]";
            if (roomId == "orc_march")
                return flags.Contains("c7_scouts")
                    ? "Enter the Crater of the Starved to the east"
                    : "Break through the Orc vanguard scouts [J / 1]";
            if (!flags.Contains("c7_orc_disaster_defeated"))
                return "Confront Orc Disaster — Geld the Starved [E]";
            return "GLUTTONY EVOLVED! Advance to Act 08: Birth of Tempest";
        }
    }
}
