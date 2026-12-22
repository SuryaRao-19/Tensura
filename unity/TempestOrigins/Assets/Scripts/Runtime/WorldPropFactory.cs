using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Shared HD-2D world prop spawner: replaces raw geometric ring markers with
    /// pixel-art shrine pedestals, directional trail signposts, wooden barricades,
    /// boss floor seals, grounded contact shadows, soft URP Light2D glows, and Y-sorting.
    /// </summary>
    public static class WorldPropFactory
    {
        public static int YSort(float py) => 100 + Mathf.RoundToInt((520f - py) * 0.5f);

        /// <summary>
        /// Smooth clamped HD-2D camera follow (Prologue/Ch 1 parity — zero black edge bars!).
        /// </summary>
        public static void FollowCamera(Camera cam, float ux, float uy, TempestOrigins.Core.Chapter2Room room, float dt = 0.05f)
        {
            if (cam == null || room == null) return;
            float mapW = room.PixelWidth / TempestOrigins.Core.Chapter2Room.PixelsPerUnit;
            float mapH = room.PixelHeight / TempestOrigins.Core.Chapter2Room.PixelsPerUnit;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float tx = halfW >= mapW * 0.5f ? mapW * 0.5f : Mathf.Clamp(ux, halfW, mapW - halfW);
            float ty = halfH >= mapH * 0.5f ? mapH * 0.5f : Mathf.Clamp(uy, halfH, mapH - halfH);
            Vector3 cur = cam.transform.position;
            float k = Mathf.Clamp01(dt * 8f);
            cam.transform.position = new Vector3(Mathf.Lerp(cur.x, tx, k), Mathf.Lerp(cur.y, ty, k), -10f);
        }

        public static GameObject AttachShadow(Transform actor, float width = 1.15f, float yOffset = -0.34f)
        {
            var tex = Resources.Load<Texture2D>("Props/shadow_oval");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            var go = new GameObject("ContactShadow");
            go.transform.SetParent(actor, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            go.transform.localScale = new Vector3(width, 0.9f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
            sr.sortingOrder = 10;
            return go;
        }

        public static GameObject SpawnProp(Transform parent, string name, string propAsset, float ux, float uy, float py,
            Color? tint = null, Color? lightColor = null, float lightRadius = 2.6f, float lightIntensity = 0.55f,
            float ppu = 32f, bool ySort = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(ux, uy, 0f);
            var tex = Resources.Load<Texture2D>("Props/" + propAsset);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.25f), ppu);
                if (tint.HasValue) sr.color = tint.Value;
                sr.sortingOrder = ySort ? YSort(py) : 25;
            }
            if (lightColor.HasValue)
            {
                var lgo = new GameObject("PropLight");
                lgo.transform.SetParent(go.transform, false);
                lgo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                var l = lgo.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = lightColor.Value;
                l.pointLightOuterRadius = lightRadius;
                l.intensity = lightIntensity;
            }
            return go;
        }

        public static GameObject SpawnShrine(Transform parent, float ux, float uy, float py)
        {
            return SpawnProp(parent, "RestShrine", "shrine_pedestal", ux, uy, py,
                lightColor: new Color(0.32f, 0.90f, 1f), lightRadius: 2.8f, lightIntensity: 0.65f, ppu: 32f, ySort: true);
        }

        public static GameObject SpawnExit(Transform parent, string name, bool east, float ux, float uy, float py)
        {
            return SpawnProp(parent, name, east ? "gate_east" : "gate_west", ux, uy, py,
                lightColor: east ? new Color(0.35f, 0.95f, 0.62f) : new Color(0.38f, 0.80f, 1f),
                lightRadius: 2.0f, lightIntensity: 0.38f, ppu: 32f, ySort: true);
        }

        public static GameObject SpawnBarricade(Transform parent, float ux, float uy, float py, bool reinforced)
        {
            return SpawnProp(parent, "Barricade", "barricade", ux, uy, py,
                tint: reinforced ? new Color(0.88f, 1f, 0.92f) : Color.white,
                lightColor: reinforced ? new Color(0.45f, 1f, 0.65f) : null,
                lightRadius: 1.9f, lightIntensity: 0.35f, ppu: 32f, ySort: true);
        }

        public static GameObject SpawnBossSeal(Transform parent, string name, float ux, float uy, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(ux, uy - 0.15f, 0f);
            go.transform.localScale = new Vector3(1.55f, 1.35f, 1f);
            var tex = Resources.Load<Texture2D>("Props/boss_seal");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 28f);
                sr.color = new Color(tint.r, tint.g, tint.b, 0.72f);
                sr.sortingOrder = 18;
            }
            var lgo = new GameObject("SealLight");
            lgo.transform.SetParent(go.transform, false);
            var l = lgo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = tint;
            l.pointLightOuterRadius = 3.2f;
            l.intensity = 0.52f;
            return go;
        }
    }
}
