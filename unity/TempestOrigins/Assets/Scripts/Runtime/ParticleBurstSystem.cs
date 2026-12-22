using System.Collections.Generic;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Crisp zero-prefab pixel-particle burst emitter for sparks, parry explosions,
    /// crystal shards, Gluttony essence motes, and bonfire rest embers.
    /// </summary>
    public sealed class ParticleBurstSystem : MonoBehaviour
    {
        private sealed class Spark
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Vel;
            public Color Color;
            public float Gravity;
            public float Life;
            public float Duration;
        }

        private readonly List<Spark> _sparks = new List<Spark>();
        private Sprite _pixelSprite;

        private void Awake()
        {
            var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 16f);
        }

        public void EmitBurst(Vector3 pos, Color color, int count, float minSpeed, float maxSpeed, float life = 0.38f, float gravity = 3.2f, float size = 0.55f)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(minSpeed, maxSpeed);
                SpawnSpark(pos, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd, color, life * Random.Range(0.7f, 1.2f), gravity, size * Random.Range(0.7f, 1.3f));
            }
        }

        public void EmitUpwardEmbers(Vector3 pos, Color color, int count, float spreadX = 0.7f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = pos + new Vector3(Random.Range(-spreadX, spreadX), Random.Range(-0.1f, 0.25f), 0f);
                Vector2 v = new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(1.8f, 3.8f));
                SpawnSpark(p, v, color, Random.Range(0.55f, 0.95f), -0.4f, Random.Range(0.38f, 0.72f));
            }
        }

        private void SpawnSpark(Vector3 pos, Vector2 vel, Color color, float life, float gravity, float size)
        {
            var go = new GameObject("Spark");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _pixelSprite;
            sr.color = color;
            sr.sortingOrder = 1650;
            _sparks.Add(new Spark
            {
                Go = go, Sr = sr, Vel = vel, Color = color,
                Gravity = gravity, Life = life, Duration = life
            });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                var s = _sparks[i];
                s.Life -= dt;
                if (s.Life <= 0f)
                {
                    Destroy(s.Go);
                    _sparks.RemoveAt(i);
                    continue;
                }
                s.Vel.y -= s.Gravity * dt;
                s.Go.transform.position += (Vector3)(s.Vel * dt);
                float a = Mathf.Clamp01(s.Life / s.Duration);
                var c = s.Color;
                c.a = a;
                s.Sr.color = c;
                s.Go.transform.localScale *= (0.985f);
            }
        }
    }
}
