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
            // Stretch root across the full screen so top/bottom HUD hugs edges on 16:10, 16:9, & ultrawide!
            var stage = canvas.Stage;
            var fullRt = (RectTransform)stage.parent;
            var topLeft = AnchorCorner(fullRt, "TopLeft", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), 440, 150);
            var topRight = AnchorCorner(fullRt, "TopRight", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), 490, 140);
            var bottomBar = AnchorCorner(fullRt, "BottomBar", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), 0, 108);
            var topCenter = AnchorCorner(fullRt, "TopCenter", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), 800, 190);
            var bottomCenter = AnchorCorner(fullRt, "BottomCenter", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), 620, 160);

            // Top-left Vitals Card w/ Slime Portrait badge
            Box(topLeft, 18, 16, 404, 118, new Color32(14, 17, 24, 232));
            Box(topLeft, 18, 16, 404, 3, Purple);
            var pTex = AnimePortraitLoader.LoadExpression("rimuru_slime", "neutral", out _);
            Box(topLeft, 28, 28, 88, 88, Panel);
            portraitImg = Art(topLeft, pTex, 30, 30, 84, 84, Color.white).GetComponent<RawImage>();

            nameLbl = Text(topLeft, "RIMURU  •  SLIME", 126, 24, 190, 24, 16, Gold, true);
            lvLbl = Text(topLeft, "Lv 1   40 S", 312, 26, 98, 22, 14, Muted);

            (hpLagBar, hpBar, hpLbl) = MakeBar(topLeft, 126, 54, 282, 18, new Color32(236, 76, 86, 255));
            (_, mpBar, mpLbl) = MakeBar(topLeft, 126, 78, 282, 16, new Color32(72, 172, 255, 255));
            (_, staBar, staLbl) = MakeBar(topLeft, 126, 99, 282, 14, new Color32(244, 200, 86, 255));

            // Top-right Objective Card
            Box(topRight, 20, 16, 452, 108, new Color32(14, 17, 24, 232));
            Box(topRight, 20, 16, 452, 3, Gold);
            roomLbl = Text(topRight, "", 38, 22, 416, 24, 16, Gold, true);
            objLbl = Text(topRight, "", 38, 50, 416, 36, 17, Color.white, true);
            compassLbl = Text(topRight, "", 38, 90, 416, 24, 13, Muted);

            // Context Interact Hint Pill (anchored above bottom dock)
            var hObj = Box(bottomCenter, 30, 12, 560, 40, new Color32(14, 18, 26, 238));
            Box(hObj, 0, 0, 4, 40, new Color32(105, 240, 165, 255));
            hintLbl = Text(hObj, "", 14, 4, 534, 32, 17, new Color32(180, 255, 210, 255), true);
            hintLbl.alignment = TextAlignmentOptions.Center;
            hintCard = hObj.gameObject;
            hintCard.SetActive(false);

            // Transient Banner Pill
            var bObj = Box(topCenter, 10, 134, 780, 48, new Color32(16, 18, 28, 242));
            Box(bObj, 0, 0, 780, 2, Gold);
            Box(bObj, 0, 46, 780, 2, Gold);
            bannerLbl = Text(bObj, "", 16, 4, 748, 40, 19, Gold, true);
            bannerLbl.alignment = TextAlignmentOptions.Center;
            bannerCard = bObj.gameObject;
            bannerCard.SetActive(false);

            // Full-width subtle obsidian bottom dock hugging screen bottom edge
            var dockBg = bottomBar.gameObject.AddComponent<Image>();
            dockBg.color = new Color32(11, 13, 18, 218);
            dockBg.raycastTarget = false;
            var dockLine = Rect(bottomBar, "TopRule", 0, 0, 0, 1);
            dockLine.anchorMin = new Vector2(0, 1);
            dockLine.anchorMax = new Vector2(1, 1);
            dockLine.pivot = new Vector2(0.5f, 1);
            dockLine.offsetMin = new Vector2(0, -1);
            dockLine.offsetMax = Vector2.zero;
            var dlImg = dockLine.gameObject.AddComponent<Image>();
            dlImg.color = new Color32(62, 68, 86, 200);
            dlImg.raycastTarget = false;

            var hotCenter = AnchorCorner(bottomBar, "HotCenter", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 1240, 88);
            string[] skillIds = { "water_blade", "body_slam", "sticky_thread" };
            for (int i = 0; i < 3; i++)
            {
                string sid = skillIds[i];
                float x = 10f + i * 168f;
                var card = Box(hotCenter, x, 8, 158, 72, new Color32(18, 22, 30, 242));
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

            MakeChip(hotCenter, 528, 18, 136, 52, "Predator [P]", Purple, onPredator);
            MakeChip(hotCenter, 674, 18, 130, 52, "Shrine [Tab]", Gold, onShrine);
            MakeChip(hotCenter, 814, 18, 128, 52, "Settings [O]", Border, onSettings);
            muteLbl = MakeChip(hotCenter, 952, 18, 118, 52, "Audio [M]", Border, onMute);
            MakeChip(hotCenter, 1080, 18, 146, 52, "Menu [Esc]", Border, onMenu);

            var ctrlLbl = Text(bottomBar, "WASD Move  •  J Attack  •  1 Skill  •  E Interact  •  Tab Shrine  •  Esc Menu", 24, 0, 620, 22, 12, Muted);
            var crt = ctrlLbl.rectTransform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = new Vector2(0, -2);
            crt.sizeDelta = new Vector2(720, 18);
            ctrlLbl.alignment = TextAlignmentOptions.Center;
        }

        private static RectTransform AnchorCorner(RectTransform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.pivot = pivot;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(w, h);
            return r;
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
        private Func<bool> onOpenConstellation;
        private TextMeshProUGUI treeError;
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
            Func<bool> openConstellation,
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

        public void OpenTree()
        {
            if (!IsOpen) return;
            if (onOpenConstellation?.Invoke() != true)
            {
                treeError.text = "Tree unavailable. Check the active save and launch through Boot.";
                return;
            }
            IsOpen = false;
            root.SetActive(false);
        }

        private void Rebuild(int selectedStat = -1)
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
            var treeButton = canvas.Button("Skill Tree  [T]", 930, 196, 330, 44, OpenTree, primary: true);
            Button focus = treeButton;
            treeError = Text(page, "", 344, 726, 910, 30, 17, Gold);

            if (tab == 0)
            {
                Text(page, $"Level {prog.Level}   •   XP {prog.Xp}/{PlayerProgression.XpToNext(prog.Level)}   •   Stat Pts: {prog.StatPoints}   •   SP: {prog.SkillPoints}   •   Coins: {prog.Coins} S",
                    344, 260, 910, 32, 18, Muted);
                if (prog.StatPoints == 0 && prog.Level < PlayerProgression.LevelCap)
                    Text(page, "Level up to earn 3 attribute points and 1 SP.", 344, 685, 900, 40, 18, Gold);
                string[] attrs = { "vitality", "strength", "agility", "magicule", "stamina" };
                for (int i = 0; i < attrs.Length; i++)
                {
                    string a = attrs[i];
                    int y = 316 + i * 68;
                    Box(page, 344, y, 910, 56, new Color32(18, 22, 30, 255));
                    Text(page, $"{a.ToUpperInvariant()}   —   Rank {prog.Stats[a]}", 370, y + 6, 480, 44, 20, Color.white, true);
                    int index = i;
                    var upgrade = canvas.Button("Upgrade  (+1)", 1044, y + 7, 194, 42, prog.StatPoints > 0 ? () =>
                    {
                        if (PlayerProgression.Spend(prog, a, skills))
                        {
                            onChanged?.Invoke($"{a.ToUpperInvariant()} increased!");
                            Rebuild(index);
                        }
                    } : (Action)null, primary: prog.StatPoints > 0);
                    if (i == selectedStat && upgrade.interactable) focus = upgrade;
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
            canvas.Focus(focus);
        }
    }
}
