using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TempestOrigins.Core
{
    // These names follow the JSON contract for both Unity and standalone tests.
    public sealed class DialogueGraph
    {
        public sealed class Node
        {
            public string speaker { get; set; }
            public string portrait { get; set; }
            public string expression { get; set; }
            public string side { get; set; }
            public string motion { get; set; }
            public string voice { get; set; }
            public string text { get; set; }

            public static Node Adapt(Chapter1Line line)
            {
                string key = line.PortraitKey;
                bool sage = key == "great_sage";
                bool dragon = key == "veldora";
                string mood = line.Emotion switch {
                    1 => "smile", 2 => "thinking", 3 => "determined", 4 => "sad_worried", _ => "neutral"
                };
                return new Node {
                    speaker = line.Speaker, text = line.Text, portrait = key, expression = mood,
                    side = sage ? "center_holo" : dragon ? "right" : key == "" ? "none" : "left",
                    motion = sage ? "pulse" : mood == "smile" ? "hop" : mood == "sad_worried" ? "slump" : "none",
                    voice = sage ? "sage_chime" : dragon ? "veldora_low" : key == "" ? "narration" : "slime"
                };
            }
        }

        public sealed class Choice
        {
            public string label { get; set; }
            public string setFlag { get; set; }
            public string nextId { get; set; }
        }

        public sealed class Conversation
        {
            public string id { get; set; }
            public string bgm { get; set; }
            public string cg { get; set; }
            public Node[] nodes { get; set; }
            public Choice[] choices { get; set; }

            // Dynamic Echo counts, discovered topics and room hints share the same player.
            public static Conversation Adapt(string act, string id, Chapter1Line[] lines, string[] labels)
            {
                var result = new Conversation {
                    id = id, bgm = "", cg = "", nodes = lines.Select(Node.Adapt).ToArray(),
                    choices = labels.Select(label => new Choice { label = label, setFlag = "", nextId = "" }).ToArray()
                };
                Validate(act, result);
                return result;
            }
        }

        public string actId { get; set; }
        public Conversation[] conversations { get; set; }
        private readonly Dictionary<string, Conversation> byId = new Dictionary<string, Conversation>();
        public Conversation Get(string id) => byId[id];

        private static readonly HashSet<string> Motions = new HashSet<string> {
            "none", "hop", "shake", "shake_subtle", "recoil", "slump", "slide_in", "fade_out", "pulse"
        };
        private static bool Token(string value) => !string.IsNullOrEmpty(value) && value.Length <= 80 &&
            value.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');
        private static bool Optional(string value) => value == "" || Token(value);
        private static bool Caption(string value, int max) => !string.IsNullOrWhiteSpace(value)
            && value.Length <= max && !value.Any(char.IsControl);

        private static bool Cast(string act, Node line)
        {
            if (act == "prologue" || act == "c1")
            {
                switch (line.portrait)
                {
                    case "": return line.side == "none";
                    case "great_sage": return line.side == "center_holo";
                    case "rimuru_slime": return line.side == "left";
                    case "veldora": return act == "c1" && line.side == "right";
                    default: return false;
                }
            }
            var actDef = SeasonCampaignCatalog.GetById(act);
            if (actDef == null) return false;
            if (line.portrait == "") return line.side == "none";
            if (line.portrait == "great_sage") return line.side == "center_holo";
            return actDef.AllowedCast.Contains(line.portrait) && (line.side == "left" || line.side == "right");
        }

        private static void Validate(string act, Conversation c)
        {
            if (SeasonCampaignCatalog.GetById(act) == null || c == null || !Token(c.id) || !Optional(c.bgm) || !Optional(c.cg)
                || c.nodes == null || c.nodes.Length == 0 || c.nodes.Length > 256 || c.choices == null || c.choices.Length > 4)
                throw new InvalidDataException("Malformed conversation in " + act);
            foreach (var line in c.nodes)
                if (line == null || !Caption(line.speaker, 80) || !Caption(line.text, 340) || !Cast(act, line)
                    || !AnimePortraitCatalog.ValidExpression(line.portrait, line.expression) || !Motions.Contains(line.motion) || !Token(line.voice))
                    throw new InvalidDataException("Invalid speaker, line or staging in " + c.id);
            var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var branch in c.choices)
                if (branch == null || !Caption(branch.label, 64) || !labels.Add(branch.label) || !Optional(branch.setFlag)
                    || !Optional(branch.nextId)) throw new InvalidDataException("Invalid choice in " + c.id);
        }

        public static DialogueGraph Load(string json, string expectedAct)
        {
            var graph = SeasonJson.Read<DialogueGraph>(json);
            if (graph == null || graph.actId != expectedAct || graph.conversations == null ||
                graph.conversations.Length == 0 || graph.conversations.Length > 256)
                throw new InvalidDataException("Invalid dialogue file for " + expectedAct);
            foreach (var c in graph.conversations)
            {
                Validate(graph.actId, c);
                if (graph.byId.ContainsKey(c.id)) throw new InvalidDataException("Duplicate conversation " + c.id);
                graph.byId.Add(c.id, c);
            }
            var visiting = new HashSet<string>();
            var done = new HashSet<string>();
            void Visit(string id)
            {
                if (id == "" || done.Contains(id)) return;
                if (!visiting.Add(id) || !graph.byId.TryGetValue(id, out var c))
                    throw new InvalidDataException("Missing or cyclic choice target " + id);
                foreach (var choice in c.choices) Visit(choice.nextId);
                visiting.Remove(id);
                done.Add(id);
            }
            foreach (string id in graph.byId.Keys) Visit(id);
            return graph;
        }
    }
}
