using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TempestOrigins.Core
{
    // Match the lower camel case wire format in both serializers.
    public sealed class SkillTreeGraph
    {
        public sealed class Branch
        {
            public string id { get; set; }
            public string name { get; set; }
            public string color { get; set; }
        }
        public sealed class Node
        {
            public string id { get; set; }
            public string name { get; set; }
            public int tier { get; set; }
            public int[] pos { get; set; }
            public string requiresFlag { get; set; }
            public int spCost { get; set; } = -1;
            public int mp { get; set; }
            public string element { get; set; }
            public int breakHits { get; set; }
            public string[] synergyTags { get; set; }
            public string summary { get; set; }
            public string branch { get; set; }
            public string type { get; set; }
            public string skillId { get; set; }
            public string[] requiresNodes { get; set; }
            public int maxRank { get; set; }
        }
        public int version { get; set; }
        public Branch[] branches { get; set; }
        public Node[] nodes { get; set; }
        private readonly Dictionary<string, Node> index = new Dictionary<string, Node>();
        public Node Find(string id) => id != null && index.TryGetValue(id, out var node) ? node : null;
        public bool Allows(string id, int rank) =>
            id != null && index.TryGetValue(id, out var node) && rank >= 1 && rank <= node.maxRank;

        public static SkillTreeGraph Load(string json, SkillCatalog catalog)
        {
            var tree = SeasonJson.Read<SkillTreeGraph>(json);
            if (tree?.version != 1 || tree.nodes == null || tree.nodes.Length == 0 || tree.nodes.Length > 512
                || tree.branches == null || tree.branches.Length != 8) throw new InvalidDataException("Invalid tree schema");
            var branches = new HashSet<string>();
            foreach (var b in tree.branches)
                if (string.IsNullOrWhiteSpace(b?.id) || string.IsNullOrWhiteSpace(b.name)
                    || b.color?.Length != 7 || b.color[0] != '#' || !b.color.Skip(1).All(Uri.IsHexDigit)
                    || !branches.Add(b.id)) throw new InvalidDataException("Invalid branch");
            var skills = new HashSet<string>(catalog.All.Select(s => s.Id));
            var mapped = new HashSet<string>();
            var kinds = new HashSet<string> { "active", "passive", "toggle", "unique", "evolution" };
            foreach (var n in tree.nodes)
            {
                if (string.IsNullOrWhiteSpace(n?.id) || tree.index.ContainsKey(n.id) || !branches.Contains(n.branch)
                    || string.IsNullOrWhiteSpace(n.name) || string.IsNullOrWhiteSpace(n.summary)
                    || n.pos?.Length != 2 || n.pos.Any(v => v < -600 || v > 600) || n.tier < 1
                    || n.spCost < 0 || n.spCost > 49 || n.requiresFlag == null || n.mp < 0 || n.breakHits < 0
                    || n.synergyTags == null || string.IsNullOrWhiteSpace(n.element)
                    || !kinds.Contains(n.type) || n.maxRank < 1 || n.maxRank > 5 || n.requiresNodes == null)
                    throw new InvalidDataException("Invalid node " + n?.id);
                tree.index.Add(n.id, n);
                if (string.IsNullOrEmpty(n.skillId)) continue;
                if (!skills.Contains(n.skillId)) throw new InvalidDataException("Unknown skill " + n.skillId);
                mapped.Add(n.skillId);
            }
            if (!skills.SetEquals(mapped)) throw new InvalidDataException("Missing skill mapping");
            var stack = new HashSet<string>();
            var done = new HashSet<string>();
            void Visit(string id)
            {
                if (done.Contains(id)) return;
                if (id == null || !tree.index.TryGetValue(id, out var node) || !stack.Add(id))
                    throw new InvalidDataException("Unknown or cyclic requirement " + id);
                var seen = new HashSet<string>();
                foreach (var next in node.requiresNodes)
                {
                    if (!seen.Add(next)) throw new InvalidDataException("Duplicate requirement " + id);
                    Visit(next);
                }
                stack.Remove(id);
                done.Add(id);
            }
            foreach (var n in tree.nodes) Visit(n.id);
            return tree;
        }
    }
}
