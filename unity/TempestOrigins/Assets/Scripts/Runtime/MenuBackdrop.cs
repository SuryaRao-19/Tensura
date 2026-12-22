using UnityEngine;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    internal sealed class MenuBackdrop
    {
        private readonly RectTransform far;
        private readonly RectTransform hero;
        private readonly RectTransform seal;
        private readonly RectTransform[] motes = new RectTransform[52];
        private float time;
        private Vector2 parallax;
        private readonly Vector2 portraitOrigin;
        private readonly Vector2 focus = new Vector2(1128, -442);

        public MenuBackdrop(RectTransform stage, string form, int act)
        {
            var texture = Resources.Load<Texture2D>("Environments/" + (act >= 2 ? "tempest_square" : "veldora_chamber"));
            far = Art(stage, texture, -80, -65, 1760, 1030, new Color32(75, 86, 128, 255));
            Box(stage, 0, 0, 1600, 900, new Color32(9, 12, 25, 143));
            // Silhouettes use the same stepped edges as the field terrain.
            for (int i = 0; i < 80; i++)
            {
                float wave = Mathf.PerlinNoise(i * 0.12f, 3.2f);
                float height = 54 + wave * 148;
                Box(stage, i * 20, 900 - height, 20, height, new Color32(7, 11, 22, 190));
                Box(stage, i * 20, 0, 20, 118 - wave * 95, new Color32(9, 14, 25, 158));
            }
            seal = Rect(stage, "Unlimited Imprisonment", 0, 0, 0, 0);
            seal.anchoredPosition = focus;
            for (int i = 0; i < 3; i++)
            {
                int sides = i == 2 ? 48 : 6;
                float radius = i == 0 ? 267 : i == 1 ? 292 : 324;
                for (int k = 0; k < sides; k++)
                {
                    float angle = k * 2 * Mathf.PI / sides + i * Mathf.PI / 6;
                    float length = 2 * radius * Mathf.Tan(Mathf.PI / sides);
                    Mark(angle, radius, i == 2 ? length - 6 : length + 1, i == 0 ? 4 : 2,
                        i == 0 ? Gold : new Color32(249, 205, 137, 168));
                    if (i == 2) Mark(angle, radius - 14, 3, k % 4 == 0 ? 17 : 6, Gold);
                }
            }
            bool human = form == "rimuru_human";
            int size = human ? 675 : 540;
            portraitOrigin = focus + new Vector2(-size * 0.5f, size * 0.5f - 18);
            hero = Art(stage, AnimePortraitLoader.Load(form), 0, 0, size, size, Color.white);
            for (int i = 0; i < motes.Length; i++)
            {
                int side = 2 + i % 5;
                motes[i] = Box(stage, 0, 0, side, side, i % 4 == 0 ? Gold : new Color32(109, 233, 255, 190));
                motes[i].localRotation = Quaternion.Euler(0, 0, 45);
            }
            Update(0, Vector2.zero, false);
        }

        private void Mark(float angle, float radius, float w, float h, Color color)
        {
            var mark = Box(seal, 0, 0, w, h, color);
            mark.pivot = new Vector2(0.5f, 0.5f);
            mark.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            mark.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg + 90);
        }

        public void Update(float dt, Vector2 input, bool reduced)
        {
            if (reduced) return;
            time += dt;
            parallax = Vector2.Lerp(parallax, input, 1 - Mathf.Exp(-dt * 5));
            far.anchoredPosition = new Vector2(-80, 65) - parallax * 24;
            seal.localRotation = Quaternion.Euler(0, 0, time * 4);
            seal.anchoredPosition = focus + parallax * 9;
            hero.anchoredPosition = portraitOrigin + parallax * 19 + Vector2.up * (7 * Mathf.Sin(time * 1.6f));
            for (int i = 0; i < motes.Length; i++)
            {
                float y = Mathf.Repeat(i * 97 + time * (10 + i % 7 * 4), 900);
                motes[i].anchoredPosition = new Vector2(i * 181 % 1600 + Mathf.Sin(time + i) * 12, -900 + y);
            }
        }
    }
}
