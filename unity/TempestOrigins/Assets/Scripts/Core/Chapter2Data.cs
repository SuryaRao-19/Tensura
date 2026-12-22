using System;
using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public sealed class Chapter2Room
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string WestId { get; }
        public string EastId { get; }
        public int PixelWidth { get; }
        public int PixelHeight { get; }
        public string Backdrop { get; }
        public (float X, float Y) EntryPx { get; }
        public (float X, float Y) WestExitPx { get; }
        public (float X, float Y) EastExitPx { get; }
        public (float X, float Y) ShrinePx { get; }
        public (float X, float Y) EchoPx { get; }

        public const float PixelsPerUnit = 32f;

        public Chapter2Room(
            string id, string displayName, string backdrop,
            string westId, string eastId,
            int w, int h,
            (float, float) entryPx, (float, float) westExitPx, (float, float) eastExitPx,
            (float, float) shrinePx, (float, float) echoPx)
        {
            Id = id;
            DisplayName = displayName;
            Backdrop = backdrop;
            WestId = westId;
            EastId = eastId;
            PixelWidth = w;
            PixelHeight = h;
            EntryPx = entryPx;
            WestExitPx = westExitPx;
            EastExitPx = eastExitPx;
            ShrinePx = shrinePx;
            EchoPx = echoPx;
        }

        public bool WalkablePixel(float px, float py, float margin = 44f)
        {
            return px >= margin && py >= margin && px <= PixelWidth - margin && py <= PixelHeight - margin;
        }

        public (float Ux, float Uy) ToUnity(float px, float py)
        {
            return (px / PixelsPerUnit, (PixelHeight - py) / PixelsPerUnit);
        }
    }

    /// <summary>
    /// Chapter 2 (Act 02: Village of the Weak) pure C# multi-room campaign data:
    /// jura_path -> goblin_village -> wolf_glade -> Direwolf Alpha (BossBattle.unity).
    /// Zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter2Data
    {
        public static readonly string[] RoomOrder = { "jura_path", "goblin_village", "wolf_glade" };

        public static readonly (float X, float Y) RigurdPx = (384f, 224f);
        public static readonly (float X, float Y) GobtaPx = (290f, 260f);
        public static readonly (float X, float Y) BarricadePx = (520f, 256f);
        public static readonly (float X, float Y) AlphaSpotPx = (480f, 256f);

        public static readonly Dictionary<string, Chapter2Room> Rooms = new Dictionary<string, Chapter2Room>
        {
            ["jura_path"] = new Chapter2Room(
                "jura_path", "Great Jura Trail", "jura_path",
                string.Empty, "goblin_village", 768, 512,
                (112f, 256f), (-100f, -100f), (684f, 256f), (210f, 340f), (520f, 150f)),

            ["goblin_village"] = new Chapter2Room(
                "goblin_village", "Goblin Village Square", "tempest_square",
                "jura_path", "wolf_glade", 768, 512,
                (112f, 256f), (80f, 256f), (684f, 256f), (260f, 160f), (600f, 380f)),

            ["wolf_glade"] = new Chapter2Room(
                "wolf_glade", "Direwolf Glade", "wolf_glade",
                "goblin_village", string.Empty, 768, 512,
                (112f, 256f), (80f, 256f), (-100f, -100f), (210f, 380f), (580f, 150f))
        };

        public static string ObjectiveText(string roomId, ICollection<string> flags)
        {
            if (roomId == "jura_path")
                return flags.Contains("c2_scouts") ? "Continue east to Goblin Village" : "Defeat the Direwolf scouts on the trail";
            if (roomId == "goblin_village")
            {
                if (!flags.Contains("c2_rigurd")) return "Speak with Elder Rigurd in the square";
                if (!flags.Contains("c2_barricade")) return "Reinforce the east barricade [E]";
                return "Follow the east road to Direwolf Glade";
            }
            if (!flags.Contains("c2_ranga_named"))
                return "Confront the Direwolf Alpha at the clearing [E]";
            return "Chapter 2 Complete! Continue to Act 03: Dwargon";
        }
    }
}
