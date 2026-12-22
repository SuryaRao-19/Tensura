using System.Collections.Generic;
using TempestOrigins.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Flickering URP Light2D component for lanterns, campfires, braziers, and echo crystals.
    /// Gives non-cave chapters true HD-2D atmospheric lighting matching the Cave.
    /// </summary>
    public sealed class LightFlicker : MonoBehaviour
    {
        public Light2D Target;
        public float BaseIntensity = 0.8f;
        public float Amplitude = 0.14f;
        public float Speed = 5.5f;
        private float seed;

        private void Awake()
        {
            seed = Random.Range(0f, 100f);
            if (Target == null) Target = GetComponent<Light2D>();
        }

        private void Update()
        {
            if (Target == null) return;
            float n = Mathf.Sin((Time.time + seed) * Speed) * 0.6f
                + Mathf.Sin((Time.time + seed * 1.7f) * (Speed * 2.13f)) * 0.4f;
            Target.intensity = Mathf.Max(0.05f, BaseIntensity + n * Amplitude);
        }
    }

    /// <summary>Short-lived floating world-space damage / PARRY / DODGE / DEVOUR label.</summary>
    public sealed class FloatingTextFX : MonoBehaviour
    {
        private TextMeshPro tmp;
        private float life = 0.82f;
        private float maxLife = 0.82f;
        private Vector3 vel = new Vector3(0f, 1.35f, 0f);

        public static void Spawn(Vector3 pos, string text, Color color, float size = 4.6f)
        {
            var go = new GameObject("FloatText");
            go.transform.position = pos + new Vector3(Random.Range(-0.22f, 0.22f), 0.72f, -0.5f);
            var fx = go.AddComponent<FloatingTextFX>();
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.sortingOrder = 600;
            t.outlineWidth = 0.22f;
            t.outlineColor = new Color32(10, 12, 18, 255);
            fx.tmp = t;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            transform.position += vel * Time.deltaTime;
            vel *= 0.92f;
            if (tmp != null)
            {
                var c = tmp.color;
                c.a = Mathf.Clamp01(life / maxLife);
                tmp.color = c;
            }
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>Brief slash arc / impact ring fadeout sprite.</summary>
    public sealed class TransientSpriteFX : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float life;
        private float maxLife;
        private float growRate;

        public static void Spawn(string propAsset, Vector3 pos, float angleDeg, Color tint, float duration, float startScale = 1f, float grow = 0f, int sort = 320)
        {
            var tex = Resources.Load<Texture2D>("Props/" + propAsset);
            if (tex == null) return;
            tex.filterMode = FilterMode.Point;
            var go = new GameObject("FX_" + propAsset);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            go.transform.localScale = Vector3.one * startScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
            sr.color = tint;
            sr.sortingOrder = sort;
            var fx = go.AddComponent<TransientSpriteFX>();
            fx.sr = sr;
            fx.life = fx.maxLife = duration;
            fx.growRate = grow;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (growRate != 0f) transform.localScale += Vector3.one * (growRate * Time.deltaTime);
            if (sr != null)
            {
                var c = sr.color;
                c.a = Mathf.Clamp01(life / maxLife);
                sr.color = c;
            }
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>Reusable enemy actor with Cave-parity telegraph/parry/stun/web/knockback AI.</summary>
    public sealed class FieldEnemyActor
    {
        public FieldEnemySpawn Spec;
        public GameObject Go;
        public Hd2dSpriteAnimator Anim;
        public SpriteRenderer Sr;
        public SpriteRenderer HpBarFill;
        public SpriteRenderer TelegraphRing;
        public Vector2 PosPx;
        public Vector2 KnockVel;
        public float Hp;
        public float HitFlash;
        public float StunTimer;
        public float WebTimer;
        public float AtkCd;
        public float TelegraphTimer;
        public bool Telegraphing;
        public bool Dead;

        public bool CanPredator(float threshold) => !Dead && Hp > 0f && Hp <= Spec.MaxHp * threshold;
    }

    /// <summary>Moving Water Blade projectile.</summary>
    public sealed class FieldProjectile
    {
        public GameObject Go;
        public Vector2 PosPx;
        public Vector2 Dir;
        public float Speed;
        public float Damage;
        public float Life;
        public string Element;
    }

    /// <summary>Sticky Thread web trap on the floor.</summary>
    public sealed class FieldTrap
    {
        public GameObject Go;
        public Vector2 PosPx;
        public float Radius;
        public float Life;
    }

    /// <summary>Collectible Echo crystal in the world.</summary>
    public sealed class FieldEchoPickup
    {
        public FieldEchoSpec Spec;
        public GameObject Go;
        public float BaseY;
        public bool Collected;
    }

    /// <summary>
    /// Shared spawner helpers so Chapters 2-7 get Cave-parity Light2D flicker,
    /// Echo crystals, enemy HP bars + orange/red parry telegraph rings, and sliding collision.
    /// </summary>
    public static class FieldStageHelpers
    {
        private static Sprite whitePixel;

        public static Sprite WhitePixel()
        {
            if (whitePixel != null) return whitePixel;
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, Color.white);
            t.Apply();
            whitePixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return whitePixel;
        }

        public static void SpawnRoomLights(Transform parent, Chapter2Room room, IReadOnlyList<FieldLightSpec> specs)
        {
            foreach (var s in specs)
            {
                var u = room.ToUnity(s.X, s.Y);
                var go = new GameObject("RoomLight");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
                var l = go.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = new Color(s.R, s.G, s.B, 1f);
                l.pointLightOuterRadius = s.Radius;
                l.intensity = s.Intensity;
                if (s.Flicker)
                {
                    var fl = go.AddComponent<LightFlicker>();
                    fl.Target = l;
                    fl.BaseIntensity = s.Intensity;
                    fl.Amplitude = s.Intensity * 0.16f;
                    fl.Speed = Random.Range(4.2f, 7.2f);
                }
            }
        }

        public static FieldEchoPickup SpawnEcho(Transform parent, Chapter2Room room, FieldEchoSpec spec)
        {
            var u = room.ToUnity(spec.X, spec.Y);
            var go = new GameObject("Echo_" + spec.Id);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            var tex = Resources.Load<Texture2D>("Props/echo_crystal");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.25f), 36f);
                sr.sortingOrder = WorldPropFactory.YSort(spec.Y);
            }
            WorldPropFactory.AttachShadow(go.transform, 0.72f, -0.22f);
            var lgo = new GameObject("EchoLight");
            lgo.transform.SetParent(go.transform, false);
            var l = lgo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(0.68f, 0.45f, 1f);
            l.pointLightOuterRadius = 2.0f;
            l.intensity = 0.55f;
            var fl = lgo.AddComponent<LightFlicker>();
            fl.Target = l;
            fl.BaseIntensity = 0.55f;
            fl.Amplitude = 0.14f;
            return new FieldEchoPickup { Spec = spec, Go = go, BaseY = u.Uy };
        }

        public static FieldEnemyActor SpawnEnemy(Transform parent, Chapter2Room room, FieldEnemySpawn spec)
        {
            var go = new GameObject("Foe_" + spec.Id);
            go.transform.SetParent(parent, false);
            var anim = go.AddComponent<Hd2dSpriteAnimator>();
            anim.Initialize(spec.SpriteSheet, spec.FrameW, spec.FrameH, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 6f),
                ["run"] = (1, 4, 10f)
            }, spec.PackAlpha ? 38f : 44f);
            anim.SetSortingOrder(WorldPropFactory.YSort(spec.Y));
            var sr = go.GetComponent<SpriteRenderer>();
            if (spec.PackAlpha) sr.color = new Color(0.88f, 0.85f, 1f, 1f);
            WorldPropFactory.AttachShadow(go.transform, spec.PackAlpha ? 1.55f : 1.32f, -0.34f);

            // Overhead miniature HP bar
            var hpBg = new GameObject("HpBg");
            hpBg.transform.SetParent(go.transform, false);
            hpBg.transform.localPosition = new Vector3(0f, spec.PackAlpha ? 1.35f : 1.15f, 0f);
            hpBg.transform.localScale = new Vector3(1.1f, 0.14f, 1f);
            var bgSr = hpBg.AddComponent<SpriteRenderer>();
            bgSr.sprite = WhitePixel();
            bgSr.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
            bgSr.sortingOrder = 400;

            var hpFill = new GameObject("HpFill");
            hpFill.transform.SetParent(go.transform, false);
            hpFill.transform.localPosition = new Vector3(0f, spec.PackAlpha ? 1.35f : 1.15f, 0f);
            hpFill.transform.localScale = new Vector3(1.04f, 0.09f, 1f);
            var fSr = hpFill.AddComponent<SpriteRenderer>();
            fSr.sprite = WhitePixel();
            fSr.color = new Color(0.95f, 0.28f, 0.34f, 1f);
            fSr.sortingOrder = 401;

            // Parry/Dodge telegraph halo (flashes orange -> bright red before lunging!)
            var ringGo = new GameObject("TelegraphRing");
            ringGo.transform.SetParent(go.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            var sealTex = Resources.Load<Texture2D>("Props/boss_seal");
            SpriteRenderer rSr = null;
            if (sealTex != null)
            {
                sealTex.filterMode = FilterMode.Point;
                rSr = ringGo.AddComponent<SpriteRenderer>();
                rSr.sprite = Sprite.Create(sealTex, new Rect(0, 0, sealTex.width, sealTex.height), new Vector2(0.5f, 0.5f), 26f);
                rSr.color = new Color(1f, 0.62f, 0.18f, 0.85f);
                rSr.sortingOrder = 25;
            }
            ringGo.SetActive(false);

            var u = room.ToUnity(spec.X, spec.Y);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            return new FieldEnemyActor
            {
                Spec = spec,
                Go = go,
                Anim = anim,
                Sr = sr,
                HpBarFill = fSr,
                TelegraphRing = rSr,
                PosPx = new Vector2(spec.X, spec.Y),
                Hp = spec.MaxHp,
                AtkCd = Random.Range(0.9f, 1.8f)
            };
        }

        public static FieldProjectile SpawnBolt(Transform parent, Chapter2Room room, Vector2 posPx, Vector2 dir, float speed, float dmg)
        {
            var go = new GameObject("WaterBlade");
            go.transform.SetParent(parent, false);
            var u = room.ToUnity(posPx.x, posPx.y);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            var tex = Resources.Load<Texture2D>("Props/water_bolt");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
                sr.sortingOrder = 310;
            }
            var lgo = new GameObject("BoltLight");
            lgo.transform.SetParent(go.transform, false);
            var l = lgo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(0.28f, 0.88f, 1f);
            l.pointLightOuterRadius = 1.8f;
            l.intensity = 0.65f;
            return new FieldProjectile { Go = go, PosPx = posPx, Dir = dir.normalized, Speed = speed, Damage = dmg, Life = 1.25f, Element = "water" };
        }

        public static FieldTrap SpawnWebTrap(Transform parent, Chapter2Room room, Vector2 posPx)
        {
            var go = new GameObject("WebTrap");
            go.transform.SetParent(parent, false);
            var u = room.ToUnity(posPx.x, posPx.y);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            go.transform.localScale = Vector3.one * 2.2f;
            var tex = Resources.Load<Texture2D>("Props/web_trap");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 28f);
                sr.sortingOrder = 22;
            }
            return new FieldTrap { Go = go, PosPx = posPx, Radius = 58f, Life = 5.5f };
        }

        public static Vector2 ResolveMove(Chapter2Room room, Vector2 posPx, float radius, IReadOnlyList<AabbObstacle> obs)
        {
            var r = RoomCollision.Resolve(new Vec2(posPx.x, posPx.y), radius, obs, 44f, room.PixelWidth - 44f, 44f, room.PixelHeight - 44f);
            return new Vector2(r.X, r.Y);
        }
    }
}
