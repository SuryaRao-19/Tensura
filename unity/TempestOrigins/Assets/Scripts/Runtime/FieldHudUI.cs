using System;
using System.Collections.Generic;
using TempestOrigins.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Retained uGUI + TextMeshPro Field HUD &amp; Shrine overlays for Acts 00–01 (P8),
    /// replacing legacy OnGUI bars/shrine panels with the obsidian/violet/gold design system.
    /// </summary>
    public sealed class FieldHudUI
    {
        private readonly GameObject root;
        private readonly MenuCanvas canvas;
        private readonly RawImage portraitImg;
        private readonly TextMeshProUGUI nameLbl, lvLbl, hpLbl, mpLbl, staLbl;
        private readonly Image hpLagBar, hpBar, mpBar, staBar;
        private readonly TextMeshProUGUI roomLbl, objLbl, compassLbl, hintLbl, bannerLbl;
        private readonly GameObject hintCard, bannerCard;
        private readonly TextMeshProUGUI[] slotTitles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] slotSubs = new TextMeshProUGUI[3];
        private readonly Image[] slotBorders = new Image[3];
        private readonly Action[] slotActions = new Action[3];
        private readonly TextMeshProUGUI muteLbl;

        public FieldHudUI(
            Transform owner,
            ProceduralSfx sfx,
            Action onPredator,
            Action onShrine,
            Action onSettings,
            Action onMute,
            Action onMenu,
            Action<string> onSkill)
        {
            root = new GameObject("Field HUD");
            root.transform.SetParent(owner, false);
            canvas = new MenuCanvas(root.transform, () => sfx?.Play("ui_click"), overlay: true);
            var stage = canvas.Stage;

            // Top-left Vitals Card w/ Slime Portrait badge
            Box(stage, 22, 18, 404, 118, new Color32(14, 17, 24, 232));
            Box(stage, 22, 18, 404, 3, Purple);
            var pTex = AnimePortraitLoader.LoadExpression("rimuru_slime", "neutral", out _);
            Box(stage, 32, 30, 88, 88, Panel);
            portraitImg = Art(stage, pTex, 34, 32, 84, 84, Color.white).GetComponent<RawImage>();

            nameLbl = Text(stage, "RIMURU  •  SLIME", 130, 26, 190, 24, 16, Gold, true);
            lvLbl = Text(stage, "Lv 1   40 S", 316, 28, 98, 22, 14, Muted);

            (hpLagBar, hpBar, hpLbl) = MakeBar(stage, 130, 56, 282, 18, new Color32(236, 76, 86, 255));
            ( _, mpBar, mpLbl) = MakeBar(stage, 130, 80, 282, 16, new Color32(72, 172, 255, 255));
            ( _, staBar, staLbl) = MakeBar(stage, 130, 101, 282, 14, new Color32(244, 200, 86, 255));

            // Top-right Objective Card
            Box(stage, 1126, 18, 452, 108, new Color32(14, 17, 24, 232));
            Box(stage, 1126, 18, 452, 3, Gold);
            roomLbl = Text(stage, "", 1144, 24, 416, 24, 16, Gold, true);
            objLbl = Text(stage, "", 1144, 52, 416, 36, 17, Color.white, true);
            compassLbl = Text(stage, "", 1144, 92, 416, 24, 13, Muted);

            // Context Interact Hint Pill
            var hObj = Box(stage, 520, 742, 560, 40, new Color32(14, 18, 26, 238));
            Box(hObj, 0, 0, 4, 40, new Color32(105, 240, 165, 255));
            hintLbl = Text(hObj, "", 14, 4, 534, 32, 17, new Color32(180, 255, 210, 255), true);
            hintLbl.alignment = TextAlignmentOptions.Center;
            hintCard = hObj.gameObject;
            hintCard.SetActive(false);

            // Transient Banner Pill
            var bObj = Box(stage, 410, 138, 780, 48, new Color32(16, 18, 28, 242));
            Box(bObj, 0, 0, 780, 2, Gold);
            Box(bObj, 0, 46, 780, 2, Gold);
            bannerLbl = Text(bObj, "", 16, 4, 748, 40, 19, Gold, true);
            bannerLbl.alignment = TextAlignmentOptions.Center;
            bannerCard = bObj.gameObject;
            bannerCard.SetActive(false);

            // Bottom Hotbar (3 Skills + Utility Actions)
            string[] skillIds = { "water_blade", "body_slam", "sticky_thread" };
            for (int i = 0; i < 3; i++)
            {
                string sid = skillIds[i];
                float x = 354f + i * 168f;
                var card = Box(stage, x, 804, 158, 72, new Color32(18, 22, 30, 242));
                slotBorders[i] = Box(card, 0, 0, 158, 3, Purple).GetComponent<Image>();
                slotTitles[i] = Text(card, "", 10, 8, 138, 28, 15, Color.white, true);
                slotSubs[i] = Text(card, "", 10, 38, 138, 24, 13, Muted);
                var img = card.GetComponent<Image>();
                img.raycastTarget = true;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                slotActions[i] = () => onSkill?.Invoke(sid);
                btn.onClick.AddListener(() => { sfx?.Play("ui_click"); onSkill?.Invoke(sid); });
            }

            MakeChip(stage, 876, 814, 136, 52, "Predator [P]", Purple, onPredator);
            MakeChip(stage, 1022, 814, 130, 52, "Shrine [Tab]", Gold, onShrine);
            MakeChip(stage, 1162, 814, 128, 52, "Settings [O]", Border, onSettings);
            muteLbl = MakeChip(stage, 1300, 814, 118, 52, "Audio [M]", Border, onMute);
            MakeChip(stage, 1428, 814, 146, 52, "Menu [Esc]", Border, onMenu);

            Text(stage, "WASD Move  •  Space Dodge  •  J Slash  •  K Charge  •  Shift Parry", 24, 836, 324, 34, 13, Muted);
        }

        private static (Image Lag, Image Fill, TextMeshProUGUI Label) MakeBar(Transform parent, float x, float y, float w, float h, Color fill)
        {
            var bg = Box(parent, x, y, w, h, new Color32(28, 32, 42, 255));
            var lag = Box(bg, 0, 0, w, h, new Color(1f, 1f, 1f, 0.45f)).GetComponent<Image>();
            var bar = Box(bg, 0, 0, w, h, fill).GetComponent<Image>();
            var lbl = Text(bg, "", 6, 0, w - 12, h, Mathf.Max(10, Mathf.RoundToInt(h - 4)), Color.white, true);
            return (lag, bar, lbl);
        }

        private static TextMeshProUGUI MakeChip(Transform parent, float x, float y, float w, float h, string text, Color accent, Action onClick)
        {
            var r = Box(parent, x, y, w, h, Panel);
            Box(r, 0, 0, w, 3, accent);
            var img = r.GetComponent<Image>();
            img.raycastTarget = true;
            var btn = r.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var lbl = Text(r, text, 6, 2, w - 12, h - 4, 14, Color.white, true);
            lbl.alignment = TextAlignmentOptions.Center;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return lbl;
        }

        public void SetVisible(bool visible)
        {
            if (root.activeSelf != visible) root.SetActive(visible);
        }

        public void UpdateView(
            string heroName, int level, int coins,
            float hp, float hpLag, int maxHp,
            float mp, int maxMp,
            float sta, float maxSta,
            string roomName, int echoes, string objective, string compass, string optionalTag,
            string hint, string banner, bool muted,
            bool hasWater, bool cdWater,
            bool hasSlam, bool cdSlam,
            bool hasThread, bool cdThread)
        {
            nameLbl.text = heroName;
            lvLbl.text = $"Lv {level}   {coins} S";

            SetBarWidth(hpLagBar, 282f, maxHp > 0 ? hpLag / maxHp : 0f);
            SetBarWidth(hpBar, 282f, maxHp > 0 ? hp / maxHp : 0f);
            hpLbl.text = $"HP {Mathf.CeilToInt(hp)}/{maxHp}";

            SetBarWidth(mpBar, 282f, maxMp > 0 ? mp / maxMp : 0f);
            mpLbl.text = $"MP {Mathf.FloorToInt(mp)}/{maxMp}";

            SetBarWidth(staBar, 282f, maxSta > 0 ? sta / maxSta : 0f);
            staLbl.text = $"STA {Mathf.FloorToInt(sta)}/{Mathf.RoundToInt(maxSta)}";

            roomLbl.text = $"{roomName}   •   Echoes {echoes}/4{(echoes >= 4 ? " (Pearl)" : "")}";
            objLbl.text = objective;
            compassLbl.text = $"Compass: {compass}   •   {optionalTag}";

            bool showHint = !string.IsNullOrEmpty(hint);
            if (hintCard.activeSelf != showHint) hintCard.SetActive(showHint);
            if (showHint) hintLbl.text = hint;

            bool showBanner = !string.IsNullOrEmpty(banner);
            if (bannerCard.activeSelf != showBanner) bannerCard.SetActive(showBanner);
            if (showBanner) bannerLbl.text = banner;

            muteLbl.text = muted ? "Muted [M]" : "Audio [M]";

            UpdateSlot(0, "[1] Water Blade", "4 MP", hasWater, cdWater);
            UpdateSlot(1, "[2] Body Slam", "0 MP", hasSlam, cdSlam);
            UpdateSlot(2, "[3] Sticky Thread", "6 MP", hasThread, cdThread);
        }

        private void UpdateSlot(int idx, string title, string cost, bool unlocked, bool onCd)
        {
            slotTitles[idx].text = unlocked ? title : $"[{idx + 1}] Locked";
            slotTitles[idx].color = unlocked ? Color.white : Muted;
            slotSubs[idx].text = unlocked ? (onCd ? "Recharging..." : cost) : "Predator [P]";
            slotBorders[idx].color = unlocked ? (onCd ? Border : Purple) : Border;
        }

        private static void SetBarWidth(Image img, float maxW, float ratio)
        {
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(maxW * Mathf.Clamp01(ratio), rt.sizeDelta.y);
        }
    }

    /// <summary>
    /// Retained uGUI + TextMeshPro Shrine panel (Stats/Level, Item Shop, Fast Travel, Constellation link).
    /// </summary>
    public sealed class ShrineOverlayUI
    {
        private readonly GameObject root;
        private readonly MenuCanvas canvas;
        private readonly ProceduralSfx sfx;
        private int tab;
        private ProgressionData prog;
        private ICollection<string> skills;
        private ICollection<string> visitedRooms;
        private string roomName;
        private Action onClose;
        private Action onOpenConstellation;
        private Action<string> onTravel;
        private Action<string> onChanged;

        public bool IsOpen { get; private set; }

        public ShrineOverlayUI(Transform owner, ProceduralSfx audio)
        {
            sfx = audio;
            root = new GameObject("Aqua Shrine Overlay");
            root.transform.SetParent(owner, false);
            canvas = new MenuCanvas(root.transform, () => sfx?.Play("ui_click"), overlay: true);
            root.SetActive(false);
        }

        public void Open(
            string currentRoomName,
            ProgressionData progression,
            ICollection<string> knownSkills,
            ICollection<string> visited,
            Action close,
            Action openConstellation,
            Action<string> travel,
            Action<string> changed)
        {
            roomName = currentRoomName;
            prog = progression;
            skills = knownSkills;
            visitedRooms = visited;
            onClose = close;
            onOpenConstellation = openConstellation;
            onTravel = travel;
            onChanged = changed;
            IsOpen = true;
            root.SetActive(true);
            Rebuild();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            root.SetActive(false);
            onClose?.Invoke();
        }

        private void Rebuild()
        {
            canvas.Clear();
            var page = canvas.Page;
            var dim = Box(page, 0, 0, 1600, 900, new Color32(7, 9, 13, 215));
            dim.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var card = Box(page, 310, 120, 980, 650, Panel);
            Box(card, 0, 0, 980, 3, Purple);
            Text(page, $"AQUA SHRINE   •   {roomName.ToUpperInvariant()}", 344, 140, 620, 38, 25, Gold, true);
            canvas.Button("Close [Esc]", 1120, 138, 140, 42, Close);

            canvas.Button("Stats / Level", 344, 196, 190, 44, () => { tab = 0; Rebuild(); }, primary: tab == 0);
            canvas.Button("Item Shop", 546, 196, 180, 44, () => { tab = 1; Rebuild(); }, primary: tab == 1);
            canvas.Button("Fast Travel", 738, 196, 180, 44, () => { tab = 2; Rebuild(); }, primary: tab == 2);
            canvas.Button("Skill Tree (Constellation)", 930, 196, 330, 44, () =>
            {
                IsOpen = false;
                root.SetActive(false);
                onOpenConstellation?.Invoke();
            }, primary: true);

            if (tab == 0)
            {
                Text(page, $"Level {prog.Level}   •   XP {prog.Xp}/{PlayerProgression.XpToNext(prog.Level)}   •   Stat Pts: {prog.StatPoints}   •   SP: {prog.SkillPoints}   •   Coins: {prog.Coins} S",
                    344, 260, 910, 32, 18, Muted);
                string[] attrs = { "vitality", "strength", "agility", "magicule", "stamina" };
                for (int i = 0; i < attrs.Length; i++)
                {
                    string a = attrs[i];
                    int y = 316 + i * 68;
                    Box(page, 344, y, 910, 56, new Color32(18, 22, 30, 255));
                    Text(page, $"{a.ToUpperInvariant()}   —   Rank {prog.Stats[a]}", 370, y + 6, 480, 44, 20, Color.white, true);
                    canvas.Button("Upgrade  (+1)", 1044, y + 7, 194, 42, prog.StatPoints > 0 ? () =>
                    {
                        if (PlayerProgression.Spend(prog, a, skills))
                        {
                            onChanged?.Invoke($"{a.ToUpperInvariant()} increased!");
                            Rebuild();
                        }
                    } : (Action)null, primary: prog.StatPoints > 0);
                }
            }
            else if (tab == 1)
            {
                string[] stock = { "herb", "salve", "iron_shield", "mana_crest", "gluttony_fang" };
                for (int i = 0; i < stock.Length; i++)
                {
                    string id = stock[i];
                    if (!GoodsCatalog.Items.ContainsKey(id)) continue;
                    int price = GoodsCatalog.Price(id, resale: false);
                    int owned = prog.Cargo.TryGetValue(id, out int q0) ? q0 : 0;
                    int y = 278 + i * 74;
                    Box(page, 344, y, 910, 62, new Color32(18, 22, 30, 255));
                    Text(page, $"{GoodsCatalog.Items[id].Label}   —   {price} S   (Owned: {owned})", 370, y + 8, 560, 44, 19, Color.white);
                    canvas.Button($"Buy ({price} S)", 1044, y + 9, 194, 44, prog.Coins >= price ? () =>
                    {
                        prog.Coins -= price;
                        prog.Cargo[id] = (prog.Cargo.TryGetValue(id, out int q) ? q : 0) + 1;
                        if (id == "iron_shield") prog.Equipped["shield"] = id;
                        else if (id == "mana_crest" || id == "gluttony_fang") prog.Equipped["accessory"] = id;
                        sfx?.Play("coin");
                        onChanged?.Invoke($"Purchased {GoodsCatalog.Items[id].Label}!");
                        Rebuild();
                    } : (Action)null, primary: prog.Coins >= price);
                }
            }
            else
            {
                for (int i = 0; i < Chapter1Data.RoomOrder.Length; i++)
                {
                    string rid = Chapter1Data.RoomOrder[i];
                    var rm = Chapter1Data.Rooms[rid];
                    bool unlocked = visitedRooms.Contains(rid);
                    int y = 286 + i * 82;
                    canvas.Button(unlocked ? $"Travel to {rm.DisplayName}" : $"{rm.DisplayName}  (Undiscovered)",
                        344, y, 910, 64, unlocked ? () =>
                        {
                            IsOpen = false;
                            root.SetActive(false);
                            onTravel?.Invoke(rid);
                        } : (Action)null, primary: unlocked);
                }
            }
        }
    }
}
