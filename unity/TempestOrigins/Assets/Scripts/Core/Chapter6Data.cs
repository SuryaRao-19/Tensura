using System.Collections.Generic;

namespace TempestOrigins.Core
{
    /// <summary>
    /// Chapter 6 (Act 06: Marshland Alliance) multi-room campaign data:
    /// marsh_gate (Treyni warning) -> shadow_reedbank (Souei spots Gelmud)
    /// -> lizard_camp (Gabiru JRPG BossBattle -> Jura Forest Alliance -> Act 07!).
    /// Pure C# 9 — zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter6Data
    {
        public static readonly string[] RoomOrder = { "marsh_gate", "shadow_reedbank", "lizard_camp" };

        public static readonly (float X, float Y) TreyniPx = (384f, 248f);
        public static readonly (float X, float Y) SoueiPx = (310f, 250f);
        public static readonly (float X, float Y) GelmudPx = (520f, 232f);
        public static readonly (float X, float Y) GabiruSpotPx = (462f, 250f);

        public static readonly Dictionary<string, Chapter2Room> Rooms = new Dictionary<string, Chapter2Room>
        {
            ["marsh_gate"] = new Chapter2Room(
                "marsh_gate", "Dryad's Misty Threshold", "marsh_gate",
                string.Empty, "shadow_reedbank", 768, 512,
                (112f, 256f), (-100f, -100f), (684f, 256f), (210f, 256f), (540f, 256f)),

            ["shadow_reedbank"] = new Chapter2Room(
                "shadow_reedbank", "Reedbank Watch", "shadow_reedbank",
                "marsh_gate", "lizard_camp", 768, 512,
                (112f, 256f), (80f, 256f), (684f, 256f), (195f, 256f), (480f, 256f)),

            ["lizard_camp"] = new Chapter2Room(
                "lizard_camp", "Lizardman Causeway Camp", "lizard_camp",
                "shadow_reedbank", string.Empty, 768, 512,
                (112f, 256f), (80f, 256f), (-100f, -100f), (235f, 256f), (420f, 180f))
        };

        public static string ObjectiveText(string roomId, ICollection<string> flags)
        {
            if (roomId == "marsh_gate")
                return flags.Contains("c6_treyni_talk")
                    ? "Cross east along the Reedbank Watch"
                    : "Speak with Dryad Treyni at the sanctuary dais [E]";
            if (roomId == "shadow_reedbank")
                return flags.Contains("c6_gelmud_seen")
                    ? "Continue east to Lizardman Causeway Camp"
                    : "Scout with Souei & spot Gelmud in the shadows [E]";
            if (!flags.Contains("c6_marsh_alliance"))
                return "Duel Gabiru, Captain of the Marsh [E]";
            return "Jura Forest Alliance Sealed! Advance to Act 07: Orc Disaster";
        }
    }
}
