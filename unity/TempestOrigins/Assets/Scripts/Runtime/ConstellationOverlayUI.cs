using System;
using System.Collections.Generic;
using TempestOrigins.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Retained uGUI + TextMeshPro Constellation Skill Tree overlay (P5.3).
    /// Edits an isolated deep-cloned SaveV3Envelope draft and only commits through
    /// GameKernel.ApplyTraining(draft) when the player clicks Apply Changes.
    /// </summary>
    public sealed class ConstellationOverlayUI
    {
        private readonly GameObject root;
        private readonly MenuCanvas canvas;
        private readonly SkillTreeGraph tree;
        private readonly ProceduralSfx sfx;
        private readonly Action<bool, string> onClosed;
        private SaveV3Envelope draft;
        private string selectedId = "predator";
        private string statusText = "";
        private Color statusColor = Muted;
        private float panX;
        private float panY = 55f;
        private float zoom = 0.72f;
        private bool isOpen;
        private Vector2 lastDrag;
        private bool dragging;

        public bool IsOpen => isOpen;

        public ConstellationOverlayUI(Transform owner, SkillTreeGraph graph, ProceduralSfx audio, Action<bool, string> closed)
        {
            tree = graph;
            sfx = audio;
            onClosed = closed;
            root = new GameObject("Constellation Skill Tree");
            root.transform.SetParent(owner, false);
            canvas = new MenuCanvas(root.transform, () => sfx?.Play("ui_click"), overlay: true);
            canvas.Stage.GetComponentInParent<Canvas>().sortingOrder = 20;
            root.SetActive(false);
        }

        public bool Open(SaveV3Envelope source)
        {
            if (tree == null || source == null) return false;
            draft = SeasonJson.Read<SaveV3Envelope>(SeasonJson.Write(source));
            if (draft.Loadouts.Count == 0)
            {
                for (int i = 1; i <= 3; i++)
                    draft.Loadouts.Add(new LoadoutPreset { Name = "Preset " + i });
            }
            if (tree.Find(selectedId) == null && tree.nodes.Length > 0)
                selectedId = tree.nodes[0].id;
            statusText = "Changes stay in draft until you click Apply Changes.";
            statusColor = Muted;
            panX = 0f;
            panY = -45f;
            zoom = 0.72f;
            isOpen = true;
            root.SetActive(true);
            Rebuild();
            return true;
        }

        public void CloseWithoutSave()
        {
            if (!isOpen) return;
            isOpen = false;
            draft = null;
            root.SetActive(false);
            onClosed?.Invoke(false, "");
        }

        public void Tick()
        {
            if (!isOpen) return;
            if (Gamepad.current?.buttonEast.wasPressedThisFrame == true) { CloseWithoutSave(); return; }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) { sfx?.Play("ui_click"); CloseWithoutSave(); return; }
                bool moved = false;
                float step = 280f * Time.unscaledDeltaTime / Mathf.Max(0.4f, zoom);
                if (kb.aKey.isPressed) { panX += step; moved = true; }
                if (kb.dKey.isPressed) { panX -= step; moved = true; }
                if (kb.wKey.isPressed) { panY -= step; moved = true; }
                if (kb.sKey.isPressed) { panY += step; moved = true; }
                if (moved) Rebuild();
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    zoom = Mathf.Clamp(zoom + Mathf.Sign(scroll) * 0.08f, 0.45f, 1.35f);
                    Rebuild();
                }

                Vector2 pos = mouse.position.ReadValue();
                if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)
                {
                    dragging = true;
                    lastDrag = pos;
                }
                else if (dragging && (mouse.rightButton.isPressed || mouse.middleButton.isPressed))
                {
                    Vector2 delta = pos - lastDrag;
                    lastDrag = pos;
                    if (delta.sqrMagnitude > 0.1f)
                    {
                        panX += delta.x / Mathf.Max(0.5f, zoom);
                        panY += delta.y / Mathf.Max(0.5f, zoom);
                        Rebuild();
                    }
                }
                else
                {
                    dragging = false;
                }
            }
        }

        private void Rebuild()
        {
            canvas.Clear();
            var page = canvas.Page;

            // Dimmed obsidian backdrop
            var bg = Box(page, 0, 0, 1600, 900, new Color32(8, 10, 14, 240));
            bg.GetComponent<Image>().raycastTarget = true;

            // Header bar
            Box(page, 0, 0, 1600, 68, Panel);
            Box(page, 0, 66, 1600, 2, Purple);
            Text(page, "CONSTELLATION SKILL TREE   ·   DRAFT MODE", 34, 14, 620, 40, 24, Gold, true);
            int sp = draft.Progression.SkillPoints;
            int refund = SkillTraining.Refund(draft, tree);
            Text(page, $"SP Available: {sp}     •     Refundable: {refund} SP     •     Lv {draft.Progression.Level}", 680, 16, 560, 36, 19, Color.white);
            Text(page, "Scroll Zoom  •  WASD / Right-Drag Pan  •  Esc Cancel", 1210, 18, 370, 32, 14, Muted);

            // Graph Viewport (left 1060x720 region)
            var view = Box(page, 24, 86, 1076, 718, new Color32(11, 14, 20, 255));
            view.gameObject.AddComponent<RectMask2D>();
            Box(view, 0, 0, 1076, 2, Border);
            Box(view, 0, 716, 1076, 2, Border);

            Vector2 center = new Vector2(538f + panX * zoom, 320f + panY * zoom);

            // 1. Connection lines (behind nodes)
            foreach (var node in tree.nodes)
            {
                Vector2 to = new Vector2(center.x + node.pos[0] * zoom, center.y + node.pos[1] * zoom);
                int childRank = SkillTraining.Rank(draft, node.id);
                Color branchCol = ParseHex(FindBranchColor(node.branch), Purple);
                foreach (var reqId in node.requiresNodes)
                {
                    var parent = tree.Find(reqId);
                    if (parent == null) continue;
                    Vector2 from = new Vector2(center.x + parent.pos[0] * zoom, center.y + parent.pos[1] * zoom);
                    int parentRank = SkillTraining.Rank(draft, parent.id);
                    Color lineCol = childRank > 0
                        ? branchCol
                        : parentRank > 0
                            ? new Color(Purple.r, Purple.g, Purple.b, 0.72f)
                            : new Color(0.24f, 0.28f, 0.35f, 0.55f);
                    DrawLine(view, from, to, childRank > 0 ? 4f : 2.5f, lineCol);
                }
            }

            Button selectedButton = null;
            // 2. Nodes
            foreach (var node in tree.nodes)
            {
                Vector2 p = new Vector2(center.x + node.pos[0] * zoom, center.y + node.pos[1] * zoom);
                int rank = SkillTraining.Rank(draft, node.id);
                bool selected = node.id == selectedId;
                bool canBuy = SkillTraining.Blocked(draft, tree, node.id) == "";
                Color branchCol = ParseHex(FindBranchColor(node.branch), Purple);

                float w = Mathf.Clamp(92f * zoom, 62f, 118f);
                float h = Mathf.Clamp(52f * zoom, 38f, 66f);

                Color border = selected ? Gold : rank >= node.maxRank ? Gold : rank > 0 ? branchCol : canBuy ? Purple : Border;
                Color fill = rank > 0 ? new Color32(28, 34, 46, 255) : canBuy ? new Color32(25, 22, 38, 255) : new Color32(14, 16, 22, 240);

                var card = Box(view, p.x - w * 0.5f, p.y - h * 0.5f, w, h, fill);
                var img = card.GetComponent<Image>();
                img.raycastTarget = true;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                if (selected) selectedButton = btn;
                string capturedId = node.id;
                btn.onClick.AddListener(() =>
                {
                    sfx?.Play("ui_click");
                    selectedId = capturedId;
                    Rebuild();
                });

                // Border frame
                float b = selected ? 3f : 2f;
                Box(card, 0, 0, w, b, border);
                Box(card, 0, h - b, w, b, border);
                Box(card, 0, 0, b, h, border);
                Box(card, w - b, 0, b, h, border);

                string tag = node.type == "evolution" ? "★ " : node.type == "passive" ? "◆ " : "";
                Text(card, tag + node.name, 5, 3, w - 10, h * 0.58f, Mathf.RoundToInt(Mathf.Clamp(13f * zoom, 10f, 14f)),
                    rank > 0 ? Color.white : canBuy ? Gold : Muted, selected || rank > 0);
                Text(card, $"{rank}/{node.maxRank}", 5, h * 0.54f, w - 10, h * 0.42f, Mathf.RoundToInt(Mathf.Clamp(12f * zoom, 9f, 13f)),
                    rank >= node.maxRank ? Gold : rank > 0 ? branchCol : Muted);
            }

            // Branch Legend strip inside top of viewport
            float lx = 14f;
            foreach (var br in tree.branches)
            {
                Color c = ParseHex(br.color, Purple);
                Box(view, lx, 12, 10, 14, c);
                Text(view, br.name.Split(' ')[0], lx + 14, 8, 92, 22, 13, Muted);
                lx += 110f;
            }

            // 3. Right Inspector Panel
            DrawInspector(page);

            // 4. Bottom Action Bar
            Box(page, 0, 818, 1600, 82, Panel);
            Box(page, 0, 818, 1600, 2, Border);
            Text(page, statusText, 30, 834, 720, 46, 17, statusColor);

            canvas.Button("Reset View", 770, 834, 150, 48, () => { panX = 0f; panY = -45f; zoom = 0.72f; Rebuild(); });
            canvas.Button($"Respec (+{refund} SP)", 934, 834, 210, 48, refund > 0 ? () =>
            {
                SkillTraining.Respec(draft, tree);
                statusText = $"Draft refunded {refund} SP. Click Apply Changes to save.";
                statusColor = Gold;
                Rebuild();
            } : (Action)null);
            canvas.Button("Cancel [Esc]", 1158, 834, 180, 48, CloseWithoutSave);
            var apply = canvas.Button("Apply Changes", 1352, 834, 220, 48, ApplyDraft, primary: true);
            canvas.Focus(selectedButton ?? apply);
        }

        private void DrawInspector(RectTransform page)
        {
            var panel = Box(page, 1118, 86, 458, 718, Panel);
            Box(panel, 0, 0, 458, 2, Purple);

            var node = tree.Find(selectedId);
            if (node == null) return;

            int rank = SkillTraining.Rank(draft, node.id);
            string blocked = SkillTraining.Blocked(draft, tree, node.id);
            int cost = SkillTraining.Cost(draft, node);
            Color branchCol = ParseHex(FindBranchColor(node.branch), Purple);
            string branchName = FindBranchName(node.branch);

            Text(panel, branchName.ToUpperInvariant(), 24, 18, 410, 24, 14, branchCol, true);
            Text(panel, node.name, 24, 42, 410, 40, 26, Gold, true);
            Text(panel, $"Type: {node.type.ToUpperInvariant()}   •   Tier {node.tier}   •   Rank {rank} / {node.maxRank}", 24, 86, 410, 24, 15, Muted);
            Text(panel, $"MP: {node.mp}   •   Element: {node.element}   •   Break Hits: {node.breakHits}", 24, 114, 410, 24, 15, Color.white);
            Text(panel, node.summary, 24, 152, 410, 96, 17, Color.white);

            string reqLine = node.requiresNodes.Length == 0 ? "Core Node" : "Requires: " + string.Join(", ", node.requiresNodes);
            Text(panel, reqLine, 24, 250, 410, 28, 14, Muted);
            if (!string.IsNullOrEmpty(node.requiresFlag))
                Text(panel, "Gate: " + node.requiresFlag.Replace('_', ' '), 24, 276, 410, 22, 13, Muted);

            if (blocked != "")
                Text(panel, blocked, 24, 298, 410, 26, 14, new Color32(255, 155, 140, 255));

            // Unlock / Upgrade button
            string buyLabel = rank >= node.maxRank ? "MAX RANK" : (rank == 0 ? $"Unlock  ({cost} SP)" : $"Upgrade Rank  ({cost} SP)");
            canvas.Button(buyLabel, 1142, 414, 410, 48, blocked == "" ? () =>
            {
                string err = SkillTraining.Buy(draft, tree, node.id);
                if (err == "")
                {
                    statusText = $"{node.name} -> Rank {SkillTraining.Rank(draft, node.id)} (draft).";
                    statusColor = Gold;
                    sfx?.Play("levelup");
                }
                else
                {
                    statusText = err;
                    statusColor = new Color32(255, 130, 130, 255);
                }
                Rebuild();
            } : (Action)null, primary: blocked == "");

            // Equip / Unequip button
            var preset = SkillTraining.Current(draft);
            bool slottable = SkillTraining.CanSlot(node) && rank > 0;
            bool isPassive = node.type == "passive";
            bool equipped = isPassive ? preset.PassivePerks.Contains(node.id) : preset.ActiveSkills.Contains(node.id);
            string eqLabel = !slottable ? (node.type == "evolution" ? "Evolution (Auto-Applies)" : "Unlock to Equip")
                : equipped ? "Unequip from Preset" : (isPassive ? "Equip Passive Slot" : "Equip Active Slot");
            canvas.Button(eqLabel, 1142, 470, 410, 44, slottable ? () =>
            {
                string err = SkillTraining.Toggle(draft, tree, node.id);
                statusText = err == "" ? $"Updated {preset.Name}." : err;
                statusColor = err == "" ? Color.white : new Color32(255, 155, 140, 255);
                Rebuild();
            } : (Action)null);

            // Preset selector (3 presets)
            Text(panel, "LOADOUT PRESETS", 24, 442, 410, 22, 14, Purple, true);
            for (int i = 0; i < Math.Min(3, draft.Loadouts.Count); i++)
            {
                int idx = i;
                bool active = draft.ActiveLoadoutIndex == idx;
                canvas.Button(active ? $"★ P{i + 1}" : $"Preset {i + 1}", 1142 + i * 140, 558, 130, 40, () =>
                {
                    SkillTraining.Select(draft, idx);
                    Rebuild();
                }, primary: active);
            }

            // Active / Passive / Assist summary
            string activeList = preset.ActiveSkills.Count == 0 ? "None" : string.Join(", ", preset.ActiveSkills);
            string passiveList = preset.PassivePerks.Count == 0 ? "None" : string.Join(", ", preset.PassivePerks);
            string assistList = preset.PartyAssists.Count == 0 ? "None" : string.Join(", ", preset.PartyAssists);

            Text(panel, $"Active ({preset.ActiveSkills.Count}/6):  {activeList}", 24, 522, 410, 44, 14, Color.white);
            Text(panel, $"Passive ({preset.PassivePerks.Count}/3):  {passiveList}", 24, 570, 410, 40, 14, Color.white);
            Text(panel, $"Assists ({preset.PartyAssists.Count}/2):  {assistList}", 24, 616, 410, 40, 14, Muted);
            Text(panel, $"Predator Devour <= {Mathf.RoundToInt(SkillTraining.DevourThreshold(draft) * 100f)}% HP  •  Rank {SkillTraining.DevourRank(draft)}", 24, 662, 410, 28, 14, Gold);
        }

        private void ApplyDraft()
        {
            var kernel = GameKernel.Instance;
            if (kernel != null)
            {
                string err = kernel.ApplyTraining(draft);
                if (err != "")
                {
                    statusText = err;
                    statusColor = new Color32(255, 130, 130, 255);
                    Rebuild();
                    return;
                }
            }
            sfx?.Play("shrine");
            isOpen = false;
            draft = null;
            root.SetActive(false);
            onClosed?.Invoke(true, "Skill Tree & Loadout applied!");
        }

        private string FindBranchColor(string branchId)
        {
            foreach (var b in tree.branches)
                if (b.id == branchId) return b.color;
            return "#8b5cf6";
        }

        private string FindBranchName(string branchId)
        {
            foreach (var b in tree.branches)
                if (b.id == branchId) return b.name;
            return branchId;
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            return ColorUtility.TryParseHtmlString(hex, out var col) ? col : fallback;
        }

        private static void DrawLine(Transform parent, Vector2 a, Vector2 b, float thickness, Color color)
        {
            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len < 1f) return;
            var r = Box(parent, 0, 0, len, thickness, color);
            r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(a.x, -a.y);
            float angle = Mathf.Atan2(-delta.y, delta.x) * Mathf.Rad2Deg;
            r.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
