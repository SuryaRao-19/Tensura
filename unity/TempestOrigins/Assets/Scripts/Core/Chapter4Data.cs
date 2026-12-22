using System.Collections.Generic;

namespace TempestOrigins.Core
{
    /// <summary>
    /// Chapter 4 (Act 04: Flame and Mask) multi-room campaign data:
    /// forest_camp (Shizu campfire trust) -> flame_trail (ember wisps)
    /// -> ifrit_arena (Ifrit 3-phase JRPG BossBattle + Human Form Unlock!).
    /// Pure C# 9 — zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter4Data
    {
        public static readonly string[] RoomOrder = { "forest_camp", "flame_trail", "ifrit_arena" };

        public static readonly (float X, float Y) ShizuPx = (392f, 256f);
        public static readonly (float X, float Y) IfritSpotPx = (520f, 256f);

        public static readonly Dictionary<string, Chapter2Room> Rooms = new Dictionary<string, Chapter2Room>
        {
            ["forest_camp"] = new Chapter2Room(
                "forest_camp", "Twilight Adventurer Camp", "forest_camp",
                string.Empty, "flame_trail", 768, 512,
                (112f, 256f), (-100f, -100f), (684f, 256f), (220f, 360f), (520f, 140f)),

            ["flame_trail"] = new Chapter2Room(
                "flame_trail", "Scorched Forest Trail", "jura_path",
                "forest_camp", "ifrit_arena", 768, 512,
                (112f, 256f), (80f, 256f), (684f, 256f), (210f, 150f), (560f, 370f)),

            ["ifrit_arena"] = new Chapter2Room(
                "ifrit_arena", "Blazing Clearing", "ifrit_arena",
                "flame_trail", string.Empty, 768, 512,
                (112f, 256f), (80f, 256f), (-100f, -100f), (200f, 360f), (420f, 140f))
        };

        public static string ObjectiveText(string roomId, ICollection<string> flags)
        {
            if (roomId == "forest_camp")
                return flags.Contains("c4_shizu_talk") ? "Follow the glowing trail east" : "Speak with Shizu by the campfire [E]";
            if (roomId == "flame_trail")
                return "Cross east to the Blazing Clearing!";
            if (!flags.Contains("c4_shizu_farewell"))
                return "Confront Ifrit and save Shizu [E]";
            return "Human Form Unlocked! Continue to Act 05: Ogre Survivors";
        }
    }
}
