using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.UI;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    internal sealed class DialoguePortrait
    {
        private readonly RectTransform root;
        private readonly RawImage face;
        private readonly RawImage rim;
        private readonly CanvasGroup group;
        private readonly Vector2 origin;
        private readonly bool hologram;
        private readonly int direction;
        private readonly RectTransform scan;
        private readonly RectTransform badge;
        private readonly TMPro.TextMeshProUGUI feeling;
        private string motion;
        private float started;
        private bool speaking;
        private bool leaving;

        public DialoguePortrait(Transform parent, int side)
        {
            hologram = side == 0;
            direction = side;
            int size = hologram ? 392 : 648;
            root = Rect(parent, hologram ? "Great Sage" : "Portrait", 0, 0, size, size);
            root.pivot = Vector2.one * 0.5f;
            origin = new Vector2(800 + 402 * side, hologram ? -326 : -383);
            root.anchoredPosition = origin;
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            if (hologram)
            {
                var center = Rect(root, "Analysis", size/2, size/2, 0, 0);
                for (int i = 0; i < 6; i++)
                {
                    float theta = i * Mathf.PI / 3;
                    var dir = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
                    var edge = Box(center, 0, 0, 238, 3, new Color32(115, 241, 255, 216));
                    edge.pivot = Vector2.one * 0.5f;
                    edge.anchoredPosition = dir * 205;
                    edge.localRotation = Quaternion.Euler(0, 0, i*60+90);
                    var pin = Box(center, 0, 0, 9, 9, Gold);
                    pin.pivot = Vector2.one * 0.5f;
                    pin.anchoredPosition = dir * 216;
                    pin.localRotation = Quaternion.Euler(0, 0, 45);
                }
            }
            rim = Art(root, null, 5 * -side, -3, size, size, Color.white).GetComponent<RawImage>();
            face = Art(root, null, 0, 0, size, size, Color.white).GetComponent<RawImage>();
            if (hologram)
            {
                for (int y = 24; y < size-24; y += 12)
                    Box(root, 43, y, size-86, 1, new Color32(101, 245, 255, 35));
                scan = Box(root, 28, 30, size-56, 2, new Color32(150, 255, 255, 146));
            }
            badge = Box(root, (size-184)/2, hologram ? size-64 : size-206, 184, 38, new Color32(11, 13, 16, 242));
            Box(badge, 0, 0, 4, 38, Purple);
            feeling = Text(badge, "", 12, 0, 160, 38, 20, Gold, true);
            feeling.alignment = TMPro.TextAlignmentOptions.Center;
            Clear();
        }

        public void Clear()
        {
            root.gameObject.SetActive(false);
            speaking = leaving = false;
        }

        public void Cue(DialogueGraph.Node line, bool active, Color light, float clock)
        {
            if (!active)
            {
                if (leaving || hologram) Clear();
                speaking = false;
                motion = "none";
                return;
            }
            var texture = AnimePortraitLoader.LoadExpression(line.portrait, line.expression, out var label);
            feeling.text = label;
            badge.gameObject.SetActive(label.Length > 0);
            if (texture == null) { Clear(); return; }
            speaking = true;
            started = clock;
            motion = line.motion;
            leaving = motion == "fade_out";
            face.texture = rim.texture = texture;
            rim.color = light;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
        }

        public void Animate(float clock, bool reduced)
        {
            if (!root.gameObject.activeSelf) return;
            float t = Mathf.Clamp01((clock - started) / 0.46f);
            float wave = Mathf.Sin(Mathf.PI * t);
            float level = speaking ? 1f : 0.58f;
            float scale = speaking ? 1.03f : 0.96f;
            var offset = Vector2.zero;
            group.alpha = 1;
            if (!reduced)
            {
                offset.y = Mathf.Cos(clock * 2.1f + direction) * 3;
                switch (motion)
                {
                    case "hop": offset.y += 32 * wave; break;
                    case "shake":
                    case "shake_subtle": offset.x = (motion == "shake" ? 15 : 6) * wave * Mathf.Sin(t*29); break;
                    case "recoil": offset.x = direction * wave * 36; scale -= wave*0.04f; break;
                    case "slump": offset.y -= 23 * Mathf.SmoothStep(0, 1, t); break;
                    case "slide_in": offset.x = direction * 200 * (1-t)*(1-t); group.alpha = t; break;
                    case "fade_out": group.alpha = 1 - Mathf.SmoothStep(0, 1, t); break;
                    case "pulse": scale += wave * 0.055f; break;
                }
                if (scan != null) scan.anchoredPosition = new Vector2(28, -40 - Mathf.Repeat(clock * 110, 310));
            }
            else if (scan != null) scan.anchoredPosition = new Vector2(28, -195);
            root.localScale = Vector3.one * scale;
            root.anchoredPosition = origin + offset;
            face.color = new Color(level, level, level, 1);
        }
    }
}
