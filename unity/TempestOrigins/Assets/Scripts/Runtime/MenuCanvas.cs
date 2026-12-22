using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TempestOrigins.Runtime
{
    // Coordinates in a centered 1600 by 900 design surface, including on ultrawide screens.
    internal sealed class MenuCanvas
    {
        public static readonly Color Ink = new Color32(11, 13, 16, 255);
        public static readonly Color Panel = new Color32(23, 27, 34, 247);
        public static readonly Color Border = new Color32(48, 54, 61, 255);
        public static readonly Color Gold = new Color32(255, 217, 146, 255);
        public static readonly Color Purple = new Color32(139, 92, 246, 255);
        public static readonly Color Muted = new Color32(183, 193, 212, 255);
        public readonly RectTransform Stage;
        public RectTransform Page { get; private set; }
        public readonly EventSystem Events;
        public readonly InputSystemUIInputModule Module;
        private static TMP_FontAsset font;
        private readonly List<Selectable> focus = new List<Selectable>();
        private readonly Action click;

        public MenuCanvas(Transform parent, Action onClick, bool overlay = false)
        {
            click = onClick;
            var root = new GameObject("Season 1", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (!overlay)
            {
                var bg = Box(root.transform, 0, 0, 0, 0, Ink);
                bg.anchorMax = Vector2.one;
                bg.anchorMin = bg.offsetMin = bg.offsetMax = Vector2.zero;
            }
            Stage = Rect(root.transform, "Stage", 0, 0, 1600, 900);
            Stage.pivot = Stage.anchorMin = Stage.anchorMax = new Vector2(0.5f, 0.5f);
            Stage.anchoredPosition = Vector2.zero;
            Events = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (Events == null)
            {
                var es = new GameObject("UI navigation", typeof(EventSystem));
                // Shared by the HUD, shrine and tree. Disabling any one overlay
                // must never disable navigation or the Input System module.
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(es, parent.gameObject.scene);
                Events = es.GetComponent<EventSystem>();
            }
            Module = Events.GetComponent<InputSystemUIInputModule>() ?? Events.gameObject.AddComponent<InputSystemUIInputModule>();
            if (Module.move == null) Module.AssignDefaultActions();
            if (font == null) font = TMP_Settings.defaultFontAsset;
            if (font == null) font = TMP_FontAsset.CreateFontAsset(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static RectTransform Box(Transform parent, float x, float y, float w, float h, Color color)
        {
            var r = Rect(parent, "Panel", x, y, w, h);
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return r;
        }

        public static RectTransform Art(Transform parent, Texture texture, float x, float y, float w, float h, Color color)
        {
            var r = Rect(parent, "Artwork", x, y, w, h);
            var image = r.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return r;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float x, float y, float w, float h, int size,
            Color color, bool bold = false)
        {
            var r = Rect(parent, "Label", x, y, w, h);
            r.gameObject.SetActive(false);
            var label = r.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = color;
            label.text = text;
            label.richText = false;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Min(14, size);
            label.overflowMode = TextOverflowModes.Ellipsis;
            r.gameObject.SetActive(true);
            return label;
        }

        public void Clear()
        {
            if (Page != null)
            {
                Page.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(Page.gameObject);
            }
            focus.Clear();
            Page = Rect(Stage, "Menu page", 0, 0, 1600, 900);
        }

        public Button Button(string title, float x, float y, float w, float h, Action invoke, bool primary = false)
        {
            var r = Box(Page, x, y, w, h, Color.white);
            r.gameObject.name = title;
            var image = r.GetComponent<Image>();
            image.raycastTarget = true;
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = primary ? new Color32(78, 49, 143, 255) : Panel;
            colors.highlightedColor = new Color32(68, 55, 96, 255);
            colors.selectedColor = new Color32(93, 62, 171, 255);
            colors.pressedColor = Purple;
            colors.disabledColor = new Color32(19, 21, 26, 225);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.interactable = invoke != null;
            Box(r, 0, 0, 4, h, primary ? Gold : Border);
            Text(r, title, 21, 0, w-36, h, h >= 54 ? 24 : 20, invoke != null ? Color.white : Muted, primary);
            if (invoke != null)
            {
                button.onClick.AddListener(() => { click(); invoke(); });
                focus.Add(button);
            }
            return button;
        }

        public void Slider(string title, int y, float value, Action<float> set)
        {
            var r = Box(Page, 112, y, 704, 58, Panel);
            var label = Text(r, title, 18, 0, 230, 58, 20, Color.white);
            var slider = r.gameObject.AddComponent<Slider>();
            r.GetComponent<Image>().raycastTarget = true;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            var track = Box(r, 260, 26, 414, 6, Border);
            var fill = Box(track, 0, 0, 0, 0, Purple);
            var knob = Box(track, 0, 0, 14, 20, Color.white);
            knob.pivot = Vector2.one * 0.5f;
            knob.anchoredPosition = Vector2.zero;
            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.targetGraphic = knob.GetComponent<Image>();
            var colors = slider.colors;
            colors.selectedColor = colors.highlightedColor = Gold;
            slider.colors = colors;
            slider.SetValueWithoutNotify(value * 100);
            label.text = $"{title}    {slider.value:0}%";
            slider.onValueChanged.AddListener(v => { label.text = $"{title}    {v:0}%"; set(v / 100f); });
            focus.Add(slider);
        }

        public void Focus(Selectable target)
        {
            Events.firstSelectedGameObject = target.gameObject;
            Events.SetSelectedGameObject(target.gameObject);
        }

        public void Select(int index = 0)
        {
            if (focus.Count == 0) return;
            for (int i = 0; i < focus.Count; i++)
            {
                focus[i].navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = focus[(i + focus.Count - 1) % focus.Count],
                    selectOnDown = focus[(i + 1) % focus.Count]
                };
            }
            var selected = focus[Mathf.Clamp(index, 0, focus.Count-1)].gameObject;
            Events.firstSelectedGameObject = selected;
            Events.SetSelectedGameObject(selected);
        }
    }
}
