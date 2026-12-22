using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_5_3_OR_NEWER
using Newtonsoft.Json;
#else
using System.Text.Json;
#endif

namespace TempestOrigins.Core
{
    public sealed class Chapter1Line
    {
        public string Speaker { get; }
        public string Text { get; }
        public string PortraitKey { get; }
        public int Emotion { get; }

        public Chapter1Line(string speaker, string text, string portraitKey = "", int emotion = 0)
        {
            Speaker = speaker;
            Text = text;
            PortraitKey = portraitKey;
            Emotion = emotion;
        }
    }

    public sealed class Chapter1Patrol
    {
        public string Uid { get; }
        public string Kind { get; }
        public float PixelX { get; }
        public float PixelY { get; }
        public bool IsMiniboss { get; }
        public string AbsorbSkill { get; }

        public Chapter1Patrol(string uid, string kind, float pixelX, float pixelY, bool isMiniboss, string absorbSkill)
        {
            Uid = uid;
            Kind = kind;
            PixelX = pixelX;
            PixelY = pixelY;
            IsMiniboss = isMiniboss;
            AbsorbSkill = absorbSkill;
        }
    }

    public sealed class Chapter1Room
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string DiscoveryText { get; }
        public string WestId { get; }
        public string EastId { get; }
        public int PixelWidth { get; }
        public int PixelHeight { get; }
        public string[] Plan { get; }
        public Chapter1Patrol[] Patrols { get; }
        public Dictionary<char, (float X, float Y)> Markers { get; }

        public const int SubTileSize = 16;
        public const int PlanCellSize = 32;
        public const float PixelsPerUnit = 32f;
        private const string BlockedChars = "#~C";

        public Chapter1Room(
            string id,
            string displayName,
            string discoveryText,
            string westId,
            string eastId,
            int pixelWidth,
            int pixelHeight,
            string[] plan,
            Chapter1Patrol[] patrols,
            (float X, float Y)? echoOverride = null)
        {
            Id = id;
            DisplayName = displayName;
            DiscoveryText = discoveryText;
            WestId = westId;
            EastId = eastId;
            PixelWidth = pixelWidth;
            PixelHeight = pixelHeight;
            Plan = plan;
            Patrols = patrols;
            Markers = new Dictionary<char, (float X, float Y)>();

            for (int y = 0; y < plan.Length; y++)
            {
                string row = plan[y];
                for (int x = 0; x < row.Length; x++)
                {
                    char c = row[x];
                    if (c == 'E' || c == '+' || c == '*' || c == '<' || c == '>')
                    {
                        Markers[c] = (x * PlanCellSize + 16f, y * PlanCellSize + 16f);
                    }
                }
            }

            if (echoOverride.HasValue)
            {
                Markers['*'] = echoOverride.Value;
            }
        }

        public bool TryGetMarker(char mark, out (float X, float Y) px)
        {
            return Markers.TryGetValue(mark, out px);
        }

        public (float X, float Y) SpawnFrom(string originRoomId)
        {
            if (!string.IsNullOrEmpty(EastId) && originRoomId == EastId && Markers.TryGetValue('>', out var east))
                return (east.X - 32f, east.Y);
            if (Markers.TryGetValue('E', out var entry))
                return entry;
            return (PixelWidth * 0.5f, PixelHeight * 0.5f);
        }

        public bool WalkableCell(int cellX, int cellY, bool isSlime = true)
        {
            int maxX = PixelWidth / SubTileSize;
            int maxY = PixelHeight / SubTileSize;
            if (cellX < 0 || cellY < 0 || cellX >= maxX || cellY >= maxY)
                return false;

            int py = cellY >> 1;
            int px = cellX >> 1;
            if (py < 0 || py >= Plan.Length || px < 0 || px >= Plan[py].Length)
                return false;

            char mark = Plan[py][px];
            if (mark == 'g')
                return isSlime && (cellX % 2 == 1);

            return BlockedChars.IndexOf(mark) < 0;
        }

        public bool WalkablePixel(float px, float py, bool isSlime = true, float radius = 8f)
        {
            if (px < radius || py < radius || px > PixelWidth - radius || py > PixelHeight - radius)
                return false;

            float[] offsets = { -radius, radius };
            for (int iy = 0; iy < offsets.Length; iy++)
            {
                for (int ix = 0; ix < offsets.Length; ix++)
                {
                    int cx = (int)Math.Floor((px + offsets[ix]) / SubTileSize);
                    int cy = (int)Math.Floor((py + offsets[iy]) / SubTileSize);
                    if (!WalkableCell(cx, cy, isSlime))
                        return false;
                }
            }
            return true;
        }

        public char NearestMarker(float px, float py, float maxDistance = 30f)
        {
            char best = '\0';
            float bestDist = maxDistance;
            foreach (var kv in Markers)
            {
                if (kv.Key == 'E') continue;
                float dx = kv.Value.X - px;
                float dy = kv.Value.Y - py;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = kv.Key;
                }
            }
            return best;
        }

        public (float Ux, float Uy) ToUnity(float px, float py)
        {
            return (px / PixelsPerUnit, (PixelHeight - py) / PixelsPerUnit);
        }

        public (float Px, float Py) FromUnity(float ux, float uy)
        {
            return (ux * PixelsPerUnit, PixelHeight - uy * PixelsPerUnit);
        }
    }

    public sealed class Chapter1SaveData
    {
        public int SchemaVersion { get; set; } = 1;
        public string RoomId { get; set; } = "cave_entry";
        public bool PrologueComplete { get; set; }
        public int PlaytimeSeconds { get; set; }
        public List<string> Flags { get; set; } = new List<string>();
        public List<string> Memories { get; set; } = new List<string>();
        public List<string> Echoes { get; set; } = new List<string>();
        public List<string> LearnedSkills { get; set; } = new List<string> { "water_blade" };
        public List<string> ClaimedEnemies { get; set; } = new List<string>();
        public List<string> VisitedRooms { get; set; } = new List<string>();
        public ProgressionData Progression { get; set; } = PlayerProgression.Initial();
    }

    /// <summary>
    /// Complete canonical data &amp; progression rules for Prologue: Second Life
    /// and Chapter 1: Storm Dragon Cave (exact maps, coordinates, puzzles, dialogue,
    /// Predator skill unlocks, Echo stones, optional Black Serpent, and Veldora pact).
    /// Pure C# 9 — zero UnityEngine dependencies.
    /// </summary>
    public static class Chapter1Data
    {
        public const string PrologueHeader = "PROLOGUE   /   SECOND LIFE";
        public const string AwakenHeader = "PROLOGUE   /   AWAKENING";
        public const string ChapterTitle = "01   /   STORM DRAGON CAVE";

        public static readonly string[] RoomOrder =
        {
            "cave_entry", "cave_pool", "cave_depths", "veldora_chamber"
        };

        // Exact landmark coordinates from game/chapter/landmarks.gd (Godot px, Y-down)
        public static readonly (float X, float Y) HerbPx = (176f, 272f);
        public static readonly (float X, float Y) RubblePx = (592f, 272f);
        public static readonly (float X, float Y) CurrentPx = (336f, 272f);
        public static readonly (float X, float Y) PitPx = (240f, 304f);
        public static readonly (float X, float Y) SilkPx = (784f, 432f);
        public static readonly (float X, float Y) SealPx = (304f, 240f);
        public static readonly (float X, float Y) DragonPx = (304f, 168f);

        public static readonly Dictionary<string, (string Skill, string Label, string RingColor, string ResultText)> FieldPuzzles =
            new Dictionary<string, (string, string, string, string)>
            {
                ["rubble"] = ("body_slam", "Clear the rubble", "gold", "The rock splits. A current tugs at the fragments."),
                ["current"] = ("water_blade", "Break the current", "blue", "The current breaks. A voice carries across the pool."),
                ["silk"] = ("sticky_thread", "Secure the loose threads", "lilac", "The strands tighten. The web hums like a harp.")
            };

        public static readonly Dictionary<string, Chapter1Room> Rooms = BuildRooms();

        private static Dictionary<string, Chapter1Room> BuildRooms()
        {
            return new Dictionary<string, Chapter1Room>
            {
                ["cave_entry"] = new Chapter1Room(
                    "cave_entry",
                    "Cave Entrance",
                    "A spring runs beneath the stone.",
                    string.Empty,
                    "cave_pool",
                    768,
                    512,
                    new[]
                    {
                        "########################",
                        "#####...#####....#######",
                        "###..*..####...C..######",
                        "####...#####...~~...####",
                        "#####g######..~~~~..C.##",
                        "##C....C..###..~~~....##",
                        "#....C....~~~...C..:..##",
                        "#......+..~~~~....::..##",
                        "#..E::::::====:::::..>##",
                        "##..:.....~~~...C.....##",
                        "##....C..~~~~~.....C.###",
                        "###.....~~~~~....#######",
                        "####..C..~~....#########",
                        "######.......###########",
                        "########################",
                        "########################"
                    },
                    new[]
                    {
                        new Chapter1Patrol("cave_entry_beetle_0", "beetle", 592f, 176f, false, "body_slam")
                    }),

                ["cave_pool"] = new Chapter1Room(
                    "cave_pool",
                    "Mirror Pool",
                    "Ripples converge at a single point.",
                    "cave_entry",
                    "cave_depths",
                    768,
                    512,
                    new[]
                    {
                        "########################",
                        "####...#######...#######",
                        "##....C..###....C....###",
                        "#....~.....C.::....:..##",
                        "#..~~~~....:::~~~~.::.##",
                        "#..~~~~~..::~~~~~~..:>##",
                        "#..C~~~~~.:~~~~~~~....##",
                        "##...C.~~.=~~~C..~~...##",
                        "#.<E:::..:=~~~..*.~.C.##",
                        "#...C.:::.:~~~...C~...##",
                        "##....~~~.+~~~~g~~~..###",
                        "###..~~~~...~~~.~~...###",
                        "####..~~.C.........C.###",
                        "#####.........C....#####",
                        "########...#############",
                        "########################"
                    },
                    new[]
                    {
                        new Chapter1Patrol("cave_pool_beetle_0", "beetle", 496f, 112f, false, "body_slam"),
                        new Chapter1Patrol("cave_pool_spider_1", "spider", 624f, 176f, false, "sticky_thread")
                    }),

                ["cave_depths"] = new Chapter1Room(
                    "cave_depths",
                    "Echo Depths",
                    "The hollow wall hums in reply.",
                    "cave_pool",
                    "veldora_chamber",
                    1024,
                    640,
                    new[]
                    {
                        "################################",
                        "#####....####......####....#####",
                        "###....C..##...C....##...*...###",
                        "###.:::.......:::::..###...#####",
                        "###.:~::::::..:...:..####g######",
                        "##..:~~...C::::.C.:..C..C...####",
                        "#..C:~~~....##....:.###......###",
                        "#...:~~~~..#######:#####..C...##",
                        "#...:~~~~~..###...:...##......##",
                        "#...:..~~~...##...:...####:..###",
                        "#.<E:C.~~~...##..+:C..###.:...##",
                        "##.....~~~..###...:...###.:..>##",
                        "##..C.~~~~..####..:C..#...:.C.##",
                        "###...~~~...####..:::::::.:..###",
                        "####..~...C..###...C....:::..###",
                        "#####....C....##.....C......####",
                        "#######.........###......#######",
                        "##########...###################",
                        "################################",
                        "################################"
                    },
                    new[]
                    {
                        new Chapter1Patrol("cave_depths_spider_0", "spider", 368f, 112f, false, "sticky_thread"),
                        new Chapter1Patrol("cave_depths_keeper_1", "spider", 848f, 336f, true, "sticky_thread")
                    }),

                ["veldora_chamber"] = new Chapter1Room(
                    "veldora_chamber",
                    "Sealed Chamber",
                    "A slow pulse stirs the air.",
                    "cave_depths",
                    "jura_path",
                    640,
                    512,
                    new[]
                    {
                        "####################",
                        "########....########",
                        "#####...C.C..#######",
                        "####..~~~~~~~..#####",
                        "###..~~.....~~..####",
                        "##..~~...*...~~..###",
                        "##..~....C....~..###",
                        "#..C~.........~C..##",
                        "#<E:===::.C.===::>##",
                        "#...~...:::...~...##",
                        "##..~~...+...~~..###",
                        "###..~~.....~~..####",
                        "####..~~~~~~~..#####",
                        "#####...C..C..######",
                        "#######......#######",
                        "####################"
                    },
                    Array.Empty<Chapter1Patrol>(),
                    echoOverride: (208f, 304f)),

                ["serpent_pit"] = new Chapter1Room(
                    "serpent_pit",
                    "Submerged Serpent Pit",
                    "Cold scales coil below the mirror pool.",
                    string.Empty,
                    string.Empty,
                    480,
                    288,
                    new[]
                    {
                        "###############",
                        "#.............#",
                        "#..E..........#",
                        "#.............#",
                        "#.............#",
                        "#.............#",
                        "#.............#",
                        "#.............#",
                        "###############"
                    },
                    new[]
                    {
                        new Chapter1Patrol("serpent_pit_boss", "serpent", 336f, 144f, true, string.Empty)
                    })
            };
        }

        // Exact verbatim Prologue lines from game/chapter/second_life.gd
        public static readonly Chapter1Line[] PrologueOpening =
        {
            new Chapter1Line("Friday   •   18:42", "I bought two hot coffees at the station. Habit. There's always someone at work who stays later than they should."),
            new Chapter1Line("Friday   •   18:44", "Tonight somebody actually made plans for me. A junior from the office wants me to meet the woman he's going to marry."),
            new Chapter1Line("Messages", "My phone lights up again. I've got a minute before they get here.")
        };

        public static readonly Dictionary<string, Chapter1Line[]> PrologueMemories =
            new Dictionary<string, Chapter1Line[]>
            {
                ["umbrella"] = new[]
                {
                    new Chapter1Line("Night clerk", "You left your umbrella at the counter again. Shall I put your name on it this time?"),
                    new Chapter1Line("Me", "Give it to the next person who asks. I've got a roof all the way to the crossing."),
                    new Chapter1Line("Night clerk", "That's the third one this month. At this rate we'll have to name the umbrella stand after you.")
                },
                ["dinner"] = new[]
                {
                    new Chapter1Line("Junior", "I know you said somewhere quiet. Is the noodle shop with the loud owner all right?"),
                    new Chapter1Line("Me", "Perfect. If you get nervous, just let him do the talking."),
                    new Chapter1Line("Junior", "Thanks. You did that for me on my first day. I never did tell you how much it helped.")
                },
                ["ticket"] = new[]
                {
                    new Chapter1Line("A worn return ticket", "The ink has run in the rain. I can just make out the station where I grew up."),
                    new Chapter1Line("A worn return ticket", "Funny how a place can feel like home long after you've stopped going back.")
                }
            };

        public static readonly Chapter1Line[] PrologueCrossing =
        {
            new Chapter1Line("Under the tracks", "They find me by the crossing. He takes her hand to introduce us. I've never seen him look so terrified. Or so happy."),
            new Chapter1Line("Under the tracks", "I start to tease him. Then a shout cuts across the traffic. A stranger is running straight at them. There's a blade in his hand."),
            new Chapter1Line("One step", "I have time to push my friend out of the way. The coffees hit the pavement. For some reason, I notice that before the pain."),
            new Chapter1Line("A voice close by", "“Stay with me. The ambulance is coming.” His jacket is under my head. He's getting soaked."),
            new Chapter1Line("One last thought", "He's alive. Good. I want to tell him to take her home. I can't seem to get enough air."),
            new Chapter1Line("Somewhere quiet", "First the pain goes. Then the cold. The last sound I hear is rain ticking against the lid of a cup."),
            new Chapter1Line("Somewhere quiet", "I thought that would be the end. So why am I still counting the drops?")
        };

        public static readonly Chapter1Line[] PrologueAwaken =
        {
            new Chapter1Line("A little later", "No light. No breathing. I try to count my fingers. That's when I discover a fairly serious shortage of fingers."),
            new Chapter1Line("A little later", "Something brushes against me. Stone, I think. My whole body folds around it, then springs back into shape."),
            new Chapter1Line("Great Sage", "Analysis complete. Your new body is a slime.", "great_sage"),
            new Chapter1Line("Slime", "A slime. Right. And the voice explaining this so calmly?", "rimuru_slime", 2),
            new Chapter1Line("Great Sage", "Great Sage. I can answer questions and analyze what you take in. Predator lets you store it inside you.", "great_sage"),
            new Chapter1Line("Slime", "I try a drop of water. Then a mouthful. Then considerably more than a mouthful. I'm going to need a new unit of measurement.", "rimuru_slime", 1),
            new Chapter1Line("Great Sage", "Stored water can be expelled under pressure. Water Blade is available.", "great_sage"),
            new Chapter1Line("Slime", "There's another sound under the dripping. A heartbeat, slow enough to miss. For now, I'll follow it.", "rimuru_slime", 0)
        };

        // Exact verbatim Chapter 1 dialogue from game/chapter/cave_story.gd
        public static readonly Dictionary<string, Chapter1Line[]> Arrival =
            new Dictionary<string, Chapter1Line[]>
            {
                ["cave_entry"] = new[]
                {
                    new Chapter1Line("Slime", "If I can feel every bump in the floor, I can find my way around. That patch of green smells almost like a pharmacy.", "rimuru_slime", 2),
                    new Chapter1Line("Great Sage", "Find the green herb just east of here. Move with WASD. Enter or E examines a nearby object.", "great_sage")
                },
                ["cave_pool"] = new[]
                {
                    new Chapter1Line("Slime", "Every ripple is flowing the wrong way. Even the water wants to know what's at the bottom of this cave.", "rimuru_slime", 0),
                    new Chapter1Line("Great Sage", "Stand inside the blue ring on the bridge and cast Water Blade. Follow the current north, then east. The violet pool is optional.", "great_sage")
                },
                ["cave_depths"] = new[]
                {
                    new Chapter1Line("Slime", "There's silk all over the walls. One thread just pulled back.", "rimuru_slime", 2),
                    new Chapter1Line("Great Sage", "Brood keeper detected. Head north around the lake, then east and south. Dodge across its web line. Watch for a second attacker.", "great_sage")
                },
                ["veldora_chamber"] = new[]
                {
                    new Chapter1Line("Slime", "The dripping stopped. I've been listening to someone breathe.", "rimuru_slime", 2),
                    new Chapter1Line("A distant voice", "Little one. You have passed the same rock twice. Shall I give you directions?", "veldora", 1),
                    new Chapter1Line("Slime", "I nearly jump out of my skin. Well, the part I'd have to imagine is skin.", "rimuru_slime", 2)
                }
            };

        public static readonly Chapter1Line[] HerbLines =
        {
            new Chapter1Line("Great Sage", "Hipokute herb stored. Its medicinal properties can help restore your body when you rest.", "great_sage"),
            new Chapter1Line("Slime", "So I can keep things inside me. I'm my own emergency kit.", "rimuru_slime", 1),
            new Chapter1Line("Great Sage", "Tap J to strike. Hold K and release to crack a shell. Space dodges. Hold Shift to guard.", "great_sage"),
            new Chapter1Line("Great Sage", "Defeat the amber beetle, or weaken it to a third of its health. Press P near the violet mark for Predator. A sample can teach you a skill.", "great_sage"),
            new Chapter1Line("Great Sage", "Follow the east passage. Aqua crystals restore health and save progress when enemies are calm. Gold stones hold optional memories.", "great_sage")
        };

        public static readonly Dictionary<string, (string Note, string Reply)> EchoNotes =
            new Dictionary<string, (string, string)>
            {
                ["cave_entry"] = ("One drop falls. The stone answers a beat later. I try it twice. Somewhere far away, something tries it twice too.", "A reply. So the cave isn't quite empty."),
                ["cave_pool"] = ("Two notes, high and low. I let a drop fall between them. For a moment the whole pool hums.", "The current carries sound farther than the air does."),
                ["cave_depths"] = ("Even the web strings sing. Just under their rattle I hear the same low note I heard at the entrance.", "Someone's been keeping time with me."),
                ["veldora_chamber"] = ("A chord, low and warm. I know that sound. It's the voice from the other side of the seal.", "All that time, we were listening to each other.")
            };

        public static readonly Chapter1Line[] VeldoraGreeting =
        {
            new Chapter1Line("Veldora", "I am Veldora, the Storm Dragon. I have put considerable effort into sounding approachable. Was it effective?", "veldora", 0),
            new Chapter1Line("Slime", "You shook a rock loose. But you're the first person who's said hello, so I'm giving you full marks.", "rimuru_slime", 1),
            new Chapter1Line("Veldora", "Person! It has been a very long time since anyone called me that.", "veldora", 1),
            new Chapter1Line("Slime", "He shows me how to read the magicules around us. The world opens up all at once. Water. Stone. Wings. And a wall that isn't there.", "rimuru_slime", 2),
            new Chapter1Line("Veldora", "Unlimited Imprisonment. A hero sealed me here three centuries ago. You may come closer. I cannot.", "veldora", 2)
        };

        public static readonly Chapter1Line[] VeldoraPrison =
        {
            new Chapter1Line("Slime", "If the hero could put that wall up, can't you take it apart?", "rimuru_slime", 2),
            new Chapter1Line("Veldora", "The spell encloses me in a space of its own. I can strike at it forever and still have only the inside to study.", "veldora", 3),
            new Chapter1Line("Great Sage", "A second observer outside the barrier could analyze its structure in parallel.", "great_sage"),
            new Chapter1Line("Slime", "Two sides of the same problem. Now that gives me an idea.", "rimuru_slime", 0)
        };

        public static readonly Chapter1Line[] VeldoraLonely =
        {
            new Chapter1Line("Slime", "When the water started tapping in time with me, was that you?", "rimuru_slime", 0),
            new Chapter1Line("Veldora", "I was conducting an experiment in acoustics. A dragon needs pursuits worthy of his intellect.", "veldora", 1),
            new Chapter1Line("Slime", "And before that?", "rimuru_slime", 2),
            new Chapter1Line("Veldora", "I used to count the hours between visitors. After the first hundred years, I found the dripping more reliable.", "veldora", 4),
            new Chapter1Line("Slime", "Then I'm glad you answered.", "rimuru_slime", 0)
        };

        public static readonly Chapter1Line[] VeldoraFriend =
        {
            new Chapter1Line("Slime", "I came from a world with trains and convenience stores. I had a job. Friends. Then I died. I haven't said that out loud until now.", "rimuru_slime", 4),
            new Chapter1Line("Veldora", "You describe a very long journey for someone who has barely moved.", "veldora", 2),
            new Chapter1Line("Slime", "It'd be easier if I had a friend here. What about you?", "rimuru_slime", 0),
            new Chapter1Line("Veldora", "I accept! I mean, if you insist. You shall have the friendship of the great Storm Dragon.", "veldora", 1),
            new Chapter1Line("Slime", "I'd shake his hand, but we've both got a problem with that right now.", "rimuru_slime", 1)
        };

        public static Chapter1Line[] BuildNamingAndPlan(bool familyBond)
        {
            var firstLine = familyBond
                ? new Chapter1Line("Veldora", "Give us a name to share. Something that will tell the world we belong to the same family.", "veldora", 0)
                : new Chapter1Line("Veldora", "Then we need a name for our travelling party. One we can both carry.", "veldora", 1);

            return new[]
            {
                firstLine,
                new Chapter1Line("Slime", "The air stirs when he laughs. Even the still water rises. A storm in a place without a sky.", "rimuru_slime", 0),
                new Chapter1Line("Slime", "Tempest. How does Veldora Tempest sound?", "rimuru_slime", 1),
                new Chapter1Line("Veldora", "Splendid! And for you, my friend, I choose Rimuru. Rimuru Tempest.", "veldora", 1),
                new Chapter1Line("Rimuru", "I try the name once. Then again. It feels like finding a key in my pocket and knowing there's a door somewhere that fits.", "rimuru_slime", 1),
                new Chapter1Line("Rimuru", "What if I take you with me? Predator could hold the prison with you inside it. Sage could study it from the outside.", "rimuru_slime", 2),
                new Chapter1Line("Great Sage", "Analysis can begin upon absorption. A time of release cannot be predicted.", "great_sage"),
                new Chapter1Line("Veldora", "Then I shall work from within. When we meet again, you must show me what the sky looks like from your height.", "veldora", 1),
                new Chapter1Line("Rimuru", "Deal. And if you hear two taps, that's me checking in.", "rimuru_slime", 1),
                new Chapter1Line("Veldora", "I shall be listening, Rimuru.", "veldora", 0)
            };
        }

        public static Chapter1Line[] BuildQuietAfterSeal(bool hasEchoPearl)
        {
            var list = new List<Chapter1Line>
            {
                new Chapter1Line("Great Sage", "Veldora and Unlimited Imprisonment stored together. Analysis in progress.", "great_sage"),
                new Chapter1Line("Rimuru", "The chamber is empty. My name comes back to me in a much smaller echo.", "rimuru_slime", 4)
            };
            if (hasEchoPearl)
            {
                list.Add(new Chapter1Line("Rimuru", "The pearl starts to sing. Four little notes, one from each stone. Then he plays them back to me, one octave lower.", "rimuru_slime", 1));
            }
            list.Add(new Chapter1Line("Rimuru", "I tap twice. Deep inside me, so faint I almost miss it, something taps twice in reply.", "rimuru_slime", 1));
            list.Add(new Chapter1Line("Rimuru", "Come on, then. Let's go find us a sky.", "rimuru_slime", 0));
            return list.ToArray();
        }

        public static string Requirement(string roomId, ICollection<string> flags, ICollection<string> knownSkills)
        {
            switch (roomId)
            {
                case "cave_entry":
                    if (!flags.Contains("herb")) return "herb";
                    if (!knownSkills.Contains("body_slam")) return "beetle";
                    if (!flags.Contains("rubble")) return "rubble";
                    return string.Empty;
                case "cave_pool":
                    if (!flags.Contains("current")) return "current";
                    if (!knownSkills.Contains("sticky_thread")) return "spider";
                    return string.Empty;
                case "cave_depths":
                    if (!flags.Contains("keeper")) return "keeper";
                    if (!flags.Contains("silk")) return "silk";
                    return string.Empty;
                case "veldora_chamber":
                    return flags.Contains("pact") ? string.Empty : "dragon";
                case "serpent_pit":
                    return "pit";
                default:
                    return string.Empty;
            }
        }

        public static string ObjectiveText(string roomId, ICollection<string> flags, ICollection<string> knownSkills)
        {
            string req = Requirement(roomId, flags, knownSkills);
            switch (req)
            {
                case "herb": return "Gather the green herb to the east";
                case "beetle": return "Weaken amber beetle   /   [P] Predator";
                case "spider": return "Weaken cave spider   /   [P] Predator";
                case "rubble": return "Cast Body Slam at the gold ring";
                case "current": return "Cast Water Blade at the blue ring";
                case "silk": return "Cast Sticky Thread at the lilac ring";
                case "keeper": return "Defeat the Brood Keeper";
                case "dragon": return "Speak at the golden seal";
                case "pit": return "Dodge the lunge. Strike as it rests.";
                default:
                    return roomId == "veldora_chamber"
                        ? "East to the sunlight"
                        : "Follow the east passage";
            }
        }

        public static (float X, float Y) ObjectiveMarkerPx(Chapter1Room room, ICollection<string> flags, ICollection<string> knownSkills)
        {
            string req = Requirement(room.Id, flags, knownSkills);
            switch (req)
            {
                case "herb": return HerbPx;
                case "rubble": return RubblePx;
                case "current": return CurrentPx;
                case "silk": return SilkPx;
                case "dragon": return SealPx;
                case "beetle":
                    return room.Patrols.Length > 0 ? (room.Patrols[0].PixelX, room.Patrols[0].PixelY) : (room.PixelWidth * 0.5f, room.PixelHeight * 0.5f);
                case "spider":
                case "keeper":
                    return room.Patrols.Length > 1 ? (room.Patrols[1].PixelX, room.Patrols[1].PixelY)
                        : room.Patrols.Length > 0 ? (room.Patrols[0].PixelX, room.Patrols[0].PixelY)
                        : (room.PixelWidth * 0.5f, room.PixelHeight * 0.5f);
                default:
                    return room.TryGetMarker('>', out var east) ? east : (room.PixelWidth - 64f, room.PixelHeight * 0.5f);
            }
        }

        public static string NearLandmark(string roomId, float px, float py, ICollection<string> flags)
        {
            float Dist(float ax, float ay) => (float)Math.Sqrt((ax - px) * (ax - px) + (ay - py) * (ay - py));

            switch (roomId)
            {
                case "cave_entry":
                    if (!flags.Contains("herb") && Dist(HerbPx.X, HerbPx.Y) <= 30f) return "herb";
                    if (!flags.Contains("rubble") && Dist(RubblePx.X, RubblePx.Y) <= 46f) return "rubble";
                    break;
                case "cave_pool":
                    if (Dist(PitPx.X, PitPx.Y) <= 26f) return "pit";
                    if (!flags.Contains("current") && Dist(CurrentPx.X, CurrentPx.Y) <= 36f) return "current";
                    break;
                case "cave_depths":
                    if (!flags.Contains("silk") && Dist(SilkPx.X, SilkPx.Y) <= 40f) return "silk";
                    break;
                case "veldora_chamber":
                    if (!flags.Contains("pact") && Dist(SealPx.X, SealPx.Y) <= 52f) return "dragon";
                    break;
            }
            return string.Empty;
        }

        public static Chapter1Line[] BuildRecapLines(Chapter1SaveData save)
        {
            string memory = save.Memories.Contains("umbrella")
                ? "A stranger out there might be walking home under my umbrella."
                : "The rain from my old life seems a long way away.";
            if (save.Memories.Contains("dinner"))
                memory = "I hope those two made it to the noodle shop. I hope he got a word in.";
            else if (save.Memories.Contains("ticket"))
                memory = "That old ticket wouldn't get me home now. But maybe I can make a new home.";

            string bond = save.Flags.Contains("family") ? "family" : "travelling companions";
            string serpent = save.Flags.Contains("serpent") ? "Serpent scale" : "Serpent unchallenged";
            string pearl = save.Echoes.Count >= 4 ? "   •   Echo Pearl" : string.Empty;
            string summary = $"{save.LearnedSkills.Count} skills   •   {save.Echoes.Count} / 4 echoes{pearl}   •   {serpent}\nChapter 1 Complete. The road to Jura is open.";

            return new[]
            {
                new Chapter1Line("Rimuru Tempest", memory + " This time I'm taking a friend with me.", "rimuru_slime", 1),
                new Chapter1Line("Storm Dragon Cave   /   Complete", "Reborn as a slime, I met a sealed dragon. We chose the name Tempest as " + bond + ". The search for a way to free him has begun.", "veldora", 1),
                new Chapter1Line("Beyond the cave", summary, "great_sage", 0)
            };
        }
    }

    public static class Chapter1SaveStore
    {
        public static string Serialize(Chapter1SaveData data)
        {
#if UNITY_5_3_OR_NEWER
            return JsonConvert.SerializeObject(data, Formatting.Indented);
#else
            return JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
#endif
        }

        public static Chapter1SaveData Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
#if UNITY_5_3_OR_NEWER
            return JsonConvert.DeserializeObject<Chapter1SaveData>(json);
#else
            return JsonSerializer.Deserialize<Chapter1SaveData>(json);
#endif
        }

        public static bool SaveAtomic(string path, Chapter1SaveData data)
        {
            if (string.IsNullOrWhiteSpace(path) || data == null)
                return false;

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string tmp = path + ".tmp";
            string bak = path + ".bak";
            string json = Serialize(data);
            File.WriteAllText(tmp, json);

            if (File.Exists(path))
            {
                File.Copy(path, bak, overwrite: true);
                File.Delete(path);
            }
            File.Move(tmp, path);
            return true;
        }

        public static Chapter1SaveData LoadWithFallback(string path)
        {
            if (TryRead(path, out var data))
                return data;
            if (TryRead(path + ".bak", out var backup))
                return backup;
            return null;
        }

        private static bool TryRead(string path, out Chapter1SaveData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;
            try
            {
                var parsed = Deserialize(File.ReadAllText(path));
                if (parsed == null || string.IsNullOrEmpty(parsed.RoomId) || !Chapter1Data.Rooms.ContainsKey(parsed.RoomId))
                    return false;
                parsed.Flags ??= new List<string>();
                parsed.Memories ??= new List<string>();
                parsed.Echoes ??= new List<string>();
                parsed.LearnedSkills ??= new List<string> { "water_blade" };
                parsed.ClaimedEnemies ??= new List<string>();
                parsed.VisitedRooms ??= new List<string>();
                parsed.Progression ??= PlayerProgression.Initial();
                data = parsed;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
