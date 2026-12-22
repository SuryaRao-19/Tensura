using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public sealed class FieldLightSpec
    {
        public float X { get; }
        public float Y { get; }
        public float Radius { get; }
        public float Intensity { get; }
        public float R { get; }
        public float G { get; }
        public float B { get; }
        public bool Flicker { get; }

        public FieldLightSpec(float x, float y, float radius, float intensity, float r, float g, float b, bool flicker = true)
        {
            X = x; Y = y; Radius = radius; Intensity = intensity; R = r; G = g; B = b; Flicker = flicker;
        }
    }

    public sealed class FieldEnemySpawn
    {
        public string Id { get; }
        public string Name { get; }
        public string SpriteSheet { get; }
        public int FrameW { get; }
        public int FrameH { get; }
        public float X { get; }
        public float Y { get; }
        public float MaxHp { get; }
        public float Damage { get; }
        public float Speed { get; }
        public int XpReward { get; }
        public int CoinReward { get; }
        public bool PackAlpha { get; }

        public FieldEnemySpawn(string id, string name, string spriteSheet, int frameW, int frameH,
            float x, float y, float maxHp, float damage, float speed, int xpReward, int coinReward, bool packAlpha = false)
        {
            Id = id; Name = name; SpriteSheet = spriteSheet; FrameW = frameW; FrameH = frameH;
            X = x; Y = y; MaxHp = maxHp; Damage = damage; Speed = speed;
            XpReward = xpReward; CoinReward = coinReward; PackAlpha = packAlpha;
        }
    }

    public sealed class FieldEchoSpec
    {
        public string Id { get; }
        public string Title { get; }
        public float X { get; }
        public float Y { get; }

        public FieldEchoSpec(string id, string title, float x, float y)
        {
            Id = id; Title = title; X = x; Y = y;
        }
    }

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
    /// Chapter 2 (Act 02: Village of the Weak) pure C# multi-room campaign data
    /// upgraded to Cave parity: real RoomCollision obstacles matching painted maps,
    /// flickering Light2D lantern/campfire specs, Echo memory crystals, and pack AI spawns.
    /// Zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter2Data
    {
        public static readonly string[] RoomOrder = { "jura_path", "goblin_village", "wolf_glade" };

        public static readonly (float X, float Y) RigurdPx = (336f, 224f);
        public static readonly (float X, float Y) GobtaPx = (272f, 290f);
        public static readonly (float X, float Y) BarricadePx = (520f, 268f);
        public static readonly (float X, float Y) AlphaSpotPx = (480f, 256f);

        public static readonly Dictionary<string, Chapter2Room> Rooms = new Dictionary<string, Chapter2Room>
        {
            ["jura_path"] = new Chapter2Room(
                "jura_path", "Great Jura Trail", "jura_path",
                string.Empty, "goblin_village", 768, 512,
                (96f, 256f), (-100f, -100f), (696f, 256f), (176f, 344f), (470f, 152f)),

            ["goblin_village"] = new Chapter2Room(
                "goblin_village", "Goblin Village Square", "tempest_square",
                "jura_path", "wolf_glade", 768, 512,
                (96f, 268f), (66f, 268f), (696f, 268f), (236f, 198f), (618f, 326f)),

            ["wolf_glade"] = new Chapter2Room(
                "wolf_glade", "Direwolf Glade", "wolf_glade",
                "goblin_village", string.Empty, 768, 512,
                (96f, 256f), (66f, 256f), (-100f, -100f), (184f, 356f), (566f, 154f))
        };

        /// <summary>Pixel-space sliding AABB obstacles aligned to the 2x painted maps.</summary>
        public static IReadOnlyList<AabbObstacle> Obstacles(string roomId)
        {
            if (roomId == "jura_path")
            {
                return new[]
                {
                    // Top & bottom pine/broadleaf canopy walls
                    new AabbObstacle(384f, 44f, 384f, 48f),
                    new AabbObstacle(384f, 486f, 384f, 28f),
                    // Creek north & south (leaves wooden bridge y=216..304 open!)
                    new AabbObstacle(584f, 108f, 28f, 108f),
                    new AabbObstacle(584f, 408f, 28f, 104f),
                    // Boulders
                    new AabbObstacle(232f, 172f, 18f, 12f),
                    new AabbObstacle(412f, 372f, 18f, 12f),
                    new AabbObstacle(172f, 412f, 22f, 14f)
                };
            }
            if (roomId == "goblin_village")
            {
                return new[]
                {
                    // Palisade top/bottom borders (leaves N/S road clear slightly)
                    new AabbObstacle(170f, 22f, 170f, 22f),
                    new AabbObstacle(598f, 22f, 170f, 22f),
                    new AabbObstacle(170f, 488f, 170f, 24f),
                    new AabbObstacle(598f, 488f, 170f, 24f),
                    // 4 Timber-and-thatch huts
                    new AabbObstacle(166f, 118f, 56f, 40f),
                    new AabbObstacle(600f, 116f, 58f, 42f),
                    new AabbObstacle(140f, 398f, 54f, 38f),
                    new AabbObstacle(630f, 396f, 56f, 40f),
                    // Central campfire ring
                    new AabbObstacle(384f, 268f, 20f, 14f)
                };
            }
            if (roomId == "wolf_glade")
            {
                return new[]
                {
                    // Moonlit forest canopy ring
                    new AabbObstacle(384f, 38f, 384f, 40f),
                    new AabbObstacle(384f, 490f, 384f, 26f),
                    new AabbObstacle(724f, 256f, 44f, 256f),
                    // North & south altar boulders
                    new AabbObstacle(440f, 162f, 22f, 14f),
                    new AabbObstacle(440f, 348f, 22f, 14f)
                };
            }
            return new AabbObstacle[0];
        }

        public static IReadOnlyList<FieldLightSpec> Lights(string roomId)
        {
            if (roomId == "jura_path")
            {
                return new[]
                {
                    new FieldLightSpec(516f, 200f, 3.6f, 0.85f, 1f, 0.80f, 0.42f, true),
                    new FieldLightSpec(256f, 320f, 3.4f, 0.78f, 1f, 0.80f, 0.42f, true),
                    new FieldLightSpec(470f, 152f, 2.2f, 0.55f, 0.65f, 0.45f, 1f, true)
                };
            }
            if (roomId == "goblin_village")
            {
                return new[]
                {
                    new FieldLightSpec(384f, 268f, 4.8f, 1.05f, 1f, 0.62f, 0.25f, true),
                    new FieldLightSpec(256f, 192f, 3.0f, 0.72f, 1f, 0.82f, 0.45f, true),
                    new FieldLightSpec(512f, 192f, 3.0f, 0.72f, 1f, 0.82f, 0.45f, true),
                    new FieldLightSpec(256f, 316f, 3.0f, 0.72f, 1f, 0.82f, 0.45f, true),
                    new FieldLightSpec(512f, 316f, 3.0f, 0.72f, 1f, 0.82f, 0.45f, true)
                };
            }
            return new[]
            {
                new FieldLightSpec(440f, 256f, 5.2f, 0.95f, 0.52f, 0.78f, 1f, true),
                new FieldLightSpec(440f, 256f, 2.8f, 0.65f, 0.68f, 0.48f, 1f, false)
            };
        }

        public static IReadOnlyList<FieldEchoSpec> Echoes(string roomId)
        {
            if (roomId == "jura_path")
                return new[] { new FieldEchoSpec("c2_echo_trail", "Wolf Track Echo", 470f, 152f) };
            if (roomId == "goblin_village")
                return new[] { new FieldEchoSpec("c2_echo_village", "Rigurd's Plea", 618f, 326f) };
            if (roomId == "wolf_glade")
                return new[] { new FieldEchoSpec("c2_echo_glade", "Tempest Fang Echo", 566f, 154f) };
            return new FieldEchoSpec[0];
        }

        public static IReadOnlyList<FieldEnemySpawn> Enemies(string roomId, ICollection<string> flags)
        {
            if (roomId == "jura_path" && !flags.Contains("c2_scouts"))
            {
                return new[]
                {
                    new FieldEnemySpawn("scout_1", "Direwolf Scout", "direwolf", 80, 64, 340f, 224f, 64f, 11f, 66f, 45, 18),
                    new FieldEnemySpawn("scout_2", "Direwolf Runner", "direwolf", 80, 64, 438f, 304f, 56f, 10f, 74f, 40, 16),
                    new FieldEnemySpawn("scout_3", "Pack Stalker", "direwolf", 80, 64, 648f, 256f, 78f, 13f, 62f, 55, 22, true)
                };
            }
            if (roomId == "goblin_village" && flags.Contains("c2_rigurd") && !flags.Contains("c2_ambush"))
            {
                return new[]
                {
                    new FieldEnemySpawn("raid_1", "Raider Wolf", "direwolf", 80, 64, 610f, 240f, 68f, 12f, 68f, 50, 20),
                    new FieldEnemySpawn("raid_2", "Raider Wolf", "direwolf", 80, 64, 640f, 300f, 68f, 12f, 68f, 50, 20)
                };
            }
            if (roomId == "wolf_glade" && !flags.Contains("c2_ranga_named"))
            {
                return new[]
                {
                    new FieldEnemySpawn("glade_escort_1", "Glade Fang", "direwolf", 80, 64, 390f, 198f, 74f, 13f, 70f, 55, 24),
                    new FieldEnemySpawn("glade_escort_2", "Glade Fang", "direwolf", 80, 64, 390f, 314f, 74f, 13f, 70f, 55, 24)
                };
            }
            return new FieldEnemySpawn[0];
        }

        public static string ObjectiveText(string roomId, ICollection<string> flags)
        {
            if (roomId == "jura_path")
                return flags.Contains("c2_scouts") ? "Continue east to Goblin Village" : "Defeat the Direwolf scouts on the trail";
            if (roomId == "goblin_village")
            {
                if (!flags.Contains("c2_rigurd")) return "Speak with Elder Rigurd in the square";
                if (!flags.Contains("c2_ambush")) return "Repel the Direwolf raiders at the east gate!";
                if (!flags.Contains("c2_barricade")) return "Reinforce the east barricade [E]";
                return "Follow the east road to Direwolf Glade";
            }
            if (!flags.Contains("c2_ranga_named"))
                return "Confront the Direwolf Alpha at the clearing [E]";
            return "Chapter 2 Complete! Continue to Act 03: Dwargon";
        }
    }
}
