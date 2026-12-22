using System.Collections.Generic;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Lightweight object pool for transient combat SpriteRenderer objects
    /// (rings, slash arcs, projectiles, loot orbs, decals) to eliminate per-hit GC churn.
    /// </summary>
    public sealed class CombatVfxPool : MonoBehaviour
    {
        private readonly Stack<GameObject> _pool = new Stack<GameObject>();
        private Transform _container;

        public int ActiveOut { get; private set; }
        public int PooledCount => _pool.Count;

        private void Awake()
        {
            var go = new GameObject("PooledSpriteRoot");
            go.transform.SetParent(transform, false);
            _container = go.transform;
        }

        public GameObject Rent(string name, Sprite sprite, Color color, Vector3 pos, Vector3 scale, int sortingOrder)
        {
            GameObject go;
            SpriteRenderer sr;
            if (_pool.Count > 0)
            {
                go = _pool.Pop();
                sr = go.GetComponent<SpriteRenderer>();
                go.SetActive(true);
            }
            else
            {
                go = new GameObject(name);
                sr = go.AddComponent<SpriteRenderer>();
                if (_container != null)
                    go.transform.SetParent(_container, false);
            }

            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;

            sr.sprite = sprite;
            sr.color = color;
            sr.flipX = false;
            sr.sortingOrder = sortingOrder;

            ActiveOut += 1;
            return go;
        }

        public void Return(GameObject go)
        {
            if (go == null)
                return;
            go.SetActive(false);
            _pool.Push(go);
            ActiveOut = Mathf.Max(0, ActiveOut - 1);
        }
    }
}
