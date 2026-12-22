using System.Collections.Generic;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Runtime sprite-sheet slicer &amp; animator for Assets/Resources/Sprites/ (hd2d_cast).
    /// Slices RGBA sheets directly at exact manifest frame sizes with Point filtering
    /// and bottom-center pivot so characters stand grounded cleanly on tiles.
    /// </summary>
    public sealed class Hd2dSpriteAnimator : MonoBehaviour
    {
        private struct ClipDef
        {
            public int Row;
            public int Frames;
            public float Fps;
        }

        private SpriteRenderer _renderer;
        private readonly Dictionary<string, Sprite[]> _clips = new Dictionary<string, Sprite[]>();
        private readonly Dictionary<string, float> _fps = new Dictionary<string, float>();
        private string _currentClip = string.Empty;
        private float _timer;
        private bool _loop = true;

        public void Initialize(string resourceName, int frameW, int frameH, Dictionary<string, (int Row, int Frames, float Fps)> clipDefs, float pixelsPerUnit = 36f)
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null)
                _renderer = gameObject.AddComponent<SpriteRenderer>();

            _clips.Clear();
            _fps.Clear();

            var tex = Resources.Load<Texture2D>("Sprites/" + resourceName);
            if (tex == null)
            {
                Debug.LogWarning("[Hd2dSpriteAnimator] Missing sprite sheet: Sprites/" + resourceName);
                return;
            }

            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            int texH = tex.height;
            foreach (var kv in clipDefs)
            {
                var def = new ClipDef { Row = kv.Value.Row, Frames = kv.Value.Frames, Fps = kv.Value.Fps };
                var sprites = new Sprite[def.Frames];
                // Unity texture Y=0 is bottom, Godot row=0 is top.
                float y = texH - (def.Row + 1) * frameH;
                for (int i = 0; i < def.Frames; i++)
                {
                    var rect = new Rect(i * frameW, y, frameW, frameH);
                    if (rect.x + rect.width <= tex.width && rect.y >= 0f && rect.y + rect.height <= tex.height)
                    {
                        sprites[i] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.14f), pixelsPerUnit);
                    }
                }
                _clips[kv.Key] = sprites;
                _fps[kv.Key] = Mathf.Max(1f, def.Fps);
            }

            _currentClip = string.Empty;
            if (_clips.ContainsKey("idle"))
                Play("idle", true);
            else if (_clips.ContainsKey("float"))
                Play("float", true);
        }

        public void Play(string clipName, bool loop = true)
        {
            if (!_clips.ContainsKey(clipName))
                return;
            if (_currentClip == clipName && _loop == loop)
                return;
            _currentClip = clipName;
            _loop = loop;
            _timer = 0f;
            ApplyFrame(0);
        }

        public void SetFlipX(bool flip)
        {
            if (_renderer != null)
                _renderer.flipX = flip;
        }

        public void SetColor(Color c)
        {
            if (_renderer != null)
                _renderer.color = c;
        }

        public void SetSortingOrder(int order)
        {
            if (_renderer != null)
                _renderer.sortingOrder = order;
        }

        private void Update()
        {
            if (_renderer == null || string.IsNullOrEmpty(_currentClip))
                return;
            if (!_clips.TryGetValue(_currentClip, out var frames) || frames.Length == 0)
                return;

            _timer += Time.deltaTime * _fps[_currentClip];
            int idx = _loop
                ? Mathf.FloorToInt(_timer) % frames.Length
                : Mathf.Min(Mathf.FloorToInt(_timer), frames.Length - 1);
            ApplyFrame(idx);
        }

        private void ApplyFrame(int idx)
        {
            if (_clips.TryGetValue(_currentClip, out var frames) && idx >= 0 && idx < frames.Length && frames[idx] != null)
                _renderer.sprite = frames[idx];
        }
    }
}
