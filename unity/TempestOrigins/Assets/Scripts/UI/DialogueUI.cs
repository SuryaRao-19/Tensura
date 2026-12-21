using TempestOrigins.Core;
using TempestOrigins.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace TempestOrigins.UI
{
    /// <summary>
    /// JRPG dialogue panel with painted anime bust portrait, role subtitle,
    /// dark obsidian top bar, violet accent divider, and blinking advance prompt.
    /// </summary>
    public sealed class DialogueUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RawImage portraitImage;
        [SerializeField] private Image topAccentBar;
        [SerializeField] private Image cardBackground;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text roleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Text continueGlyph;

        [SerializeField] private float blinkInterval = 0.48f;

        private float _blinkTimer;
        private bool _visible;

        private void Awake()
        {
            if (cardBackground != null) cardBackground.color = ThemePalette.Card;
            if (topAccentBar != null) topAccentBar.color = ThemePalette.Violet;
            if (speakerText != null) speakerText.color = ThemePalette.Gold;
            if (roleText != null) roleText.color = ThemePalette.VioletLight;
            if (bodyText != null) bodyText.color = ThemePalette.Ink;
            if (continueGlyph != null) continueGlyph.color = ThemePalette.Gold;
            Hide();
        }

        private void Update()
        {
            if (!_visible || continueGlyph == null)
                return;

            _blinkTimer += Time.unscaledDeltaTime;
            if (_blinkTimer >= blinkInterval)
            {
                _blinkTimer = 0f;
                continueGlyph.enabled = !continueGlyph.enabled;
            }
        }

        public void ShowLine(string speaker, string text, int studyId = -1)
        {
            _visible = true;
            _blinkTimer = 0f;

            var info = AnimePortraitCatalog.ResolveInfo(speaker, studyId);
            if (speakerText != null) speakerText.text = info != null ? info.Name : speaker;
            if (roleText != null) roleText.text = info != null ? info.Role : string.Empty;
            if (bodyText != null) bodyText.text = text;

            if (portraitImage != null)
            {
                var tex = AnimePortraitLoader.Load(speaker, studyId);
                portraitImage.texture = tex;
                portraitImage.enabled = tex != null;
            }

            if (continueGlyph != null)
            {
                continueGlyph.text = "▸";
                continueGlyph.enabled = true;
            }

            if (panelRoot != null) panelRoot.SetActive(true);
        }

        public void Hide()
        {
            _visible = false;
            if (panelRoot != null) panelRoot.SetActive(false);
        }
    }
}
