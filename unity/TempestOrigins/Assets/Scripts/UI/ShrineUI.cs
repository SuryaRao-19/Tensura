using System;
using System.Collections.Generic;
using TempestOrigins.Core;
using TempestOrigins.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace TempestOrigins.UI
{
    /// <summary>
    /// 12-page Shrine / Merchant / Equipment / Satchel / Codex &amp; Bonds UI shell.
    /// Delegates all transactions and rollbacks to RestShrineService.
    /// </summary>
    public sealed class ShrineUI : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Image panelBackground;
        [SerializeField] private Image leftAccentStrip;
        [SerializeField] private Text pageTitleText;
        [SerializeField] private Text walletHeaderText;
        [SerializeField] private RawImage portraitImage;
        [SerializeField] private Text portraitNameText;
        [SerializeField] private Text portraitRoleText;
        [SerializeField] private Text portraitDetailText;
        [SerializeField] private Text statusFooterText;

        public ShrinePage CurrentPage { get; private set; } = ShrinePage.Rest;
        public string LastMessage { get; private set; } = string.Empty;

        private ProgressionData _progression;
        private IDictionary<string, int> _bag;
        private CombatState _combat;
        private string _siteId;
        private Func<bool> _commitSave;

        private void Awake()
        {
            if (panelBackground != null) panelBackground.color = ThemePalette.Background;
            if (leftAccentStrip != null) leftAccentStrip.color = ThemePalette.Violet;
            if (pageTitleText != null) pageTitleText.color = ThemePalette.Gold;
            if (walletHeaderText != null) walletHeaderText.color = ThemePalette.VioletLight;
            if (portraitNameText != null) portraitNameText.color = ThemePalette.Gold;
            if (portraitRoleText != null) portraitRoleText.color = ThemePalette.VioletLight;
            if (portraitDetailText != null) portraitDetailText.color = ThemePalette.Ink;
            if (statusFooterText != null) statusFooterText.color = ThemePalette.Gold;
            Close();
        }

        public void Open(
            ProgressionData progression,
            IDictionary<string, int> bag,
            CombatState combat,
            string siteId,
            Func<bool> commitSave,
            ShrinePage initialPage = ShrinePage.Rest)
        {
            _progression = progression;
            _bag = bag;
            _combat = combat;
            _siteId = siteId;
            _commitSave = commitSave;
            if (rootPanel != null) rootPanel.SetActive(true);
            SelectPage(initialPage);
        }

        public void Close()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        public void SelectPage(ShrinePage page)
        {
            CurrentPage = page;
            LastMessage = string.Empty;

            if (pageTitleText != null)
                pageTitleText.text = $"‹  {RestShrineService.PageTitles[(int)page]}  ›";

            RefreshHeader();
            ApplyDefaultPortraitForPage(page);
            SetFooter(_siteId);
        }

        public void TriggerRest()
        {
            LastMessage = RestShrineService.RestAndRefill(_progression, _siteId, _combat, _commitSave);
            RefreshHeader();
            SetFooter(LastMessage);
        }

        public void TriggerCodexSelection(string characterKey)
        {
            var info = AnimePortraitCatalog.ResolveInfo(characterKey);
            if (info == null)
                return;

            if (portraitImage != null)
            {
                var tex = AnimePortraitLoader.Load(info.Key);
                portraitImage.texture = tex;
                portraitImage.enabled = tex != null;
            }
            if (portraitNameText != null) portraitNameText.text = info.Name;
            if (portraitRoleText != null) portraitRoleText.text = info.Role;
            if (portraitDetailText != null) portraitDetailText.text = $"{info.Description}\n\n{info.Quote}";
            SetFooter(info.Quote);
        }

        public void TriggerTrade(string itemId, bool sell, bool hasSmithy = false, bool hasResearch = false)
        {
            var stock = RestShrineService.GetStock(CurrentPage, _siteId, _progression.Level, hasSmithy, hasResearch);
            LastMessage = RestShrineService.BuyOrSell(_progression, _bag, stock, itemId, sell, _commitSave);
            RefreshHeader();
            SetFooter(LastMessage);
        }

        public void TriggerEquip(string slot, string itemId)
        {
            LastMessage = RestShrineService.EquipGear(_progression, _bag, slot, itemId, _commitSave);
            RefreshHeader();
            SetFooter(LastMessage);
        }

        private void ApplyDefaultPortraitForPage(ShrinePage page)
        {
            string speaker = page switch
            {
                ShrinePage.Equipment => "rimuru_slime",
                ShrinePage.Satchel => "rimuru_slime",
                ShrinePage.Apothecary => "shuna",
                ShrinePage.RoadsideTrader => "gobta",
                ShrinePage.CodexAndBonds => "rimuru_human",
                _ => "great_sage"
            };
            TriggerCodexSelection(speaker);
        }

        private void RefreshHeader()
        {
            if (walletHeaderText == null || _progression == null)
                return;
            int nextXp = PlayerProgression.XpToNext(_progression.Level);
            walletHeaderText.text = $"Lv {_progression.Level}   XP {_progression.Xp}/{nextXp}    {_progression.Coins} S";
        }

        private void SetFooter(string message)
        {
            if (statusFooterText != null)
                statusFooterText.text = message ?? string.Empty;
        }
    }
}
