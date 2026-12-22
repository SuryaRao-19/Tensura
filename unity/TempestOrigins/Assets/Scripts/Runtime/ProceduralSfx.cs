using System.Collections.Generic;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Zero-dependency procedural SFX synthesizer for Tempest Origins.
    /// Generates crisp offline AudioClips on demand (slash, heavy, parry, dodge,
    /// cast, hit, absorb, synergy, levelup, hurt) with zero external audio files.
    /// </summary>
    public sealed class ProceduralSfx : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private AudioSource _source;
        private AudioSource _ambient;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        public bool Muted { get; private set; }

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.45f;

            _clips["slash"] = MakeSweep("slash", 0.11f, 520f, 180f, 0.25f, noiseMix: 0.55f);
            _clips["heavy"] = MakeSweep("heavy", 0.22f, 240f, 70f, 0.42f, noiseMix: 0.40f);
            _clips["hit"] = MakeSweep("hit", 0.08f, 190f, 65f, 0.35f, noiseMix: 0.35f);
            _clips["dodge"] = MakeSweep("dodge", 0.14f, 680f, 300f, 0.18f, noiseMix: 0.72f);
            _clips["cast"] = MakeChord("cast", 0.20f, new[] { 440f, 659.25f, 880f }, 0.22f);
            _clips["parry"] = MakeChord("parry", 0.28f, new[] { 1046.5f, 1567.98f, 2093f }, 0.32f);
            _clips["synergy"] = MakeChord("synergy", 0.32f, new[] { 587.33f, 880f, 1174.66f }, 0.30f);
            _clips["absorb"] = MakeSweep("absorb", 0.26f, 320f, 960f, 0.26f, noiseMix: 0.08f);
            _clips["levelup"] = MakeArpeggio("levelup", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.08f, 0.30f);
            _clips["hurt"] = MakeSweep("hurt", 0.15f, 160f, 58f, 0.34f, noiseMix: 0.25f);
            _clips["shrine"] = MakeChord("shrine", 0.35f, new[] { 392f, 587.33f, 783.99f }, 0.20f);
            _clips["ui_click"] = MakeSweep("ui_click", 0.045f, 820f, 1120f, 0.14f, noiseMix: 0.02f);

            // Soft looping ambient cave drone (low fifth + gentle shimmer)
            _ambient = gameObject.AddComponent<AudioSource>();
            _ambient.loop = true;
            _ambient.spatialBlend = 0f;
            _ambient.volume = 0.08f;
            _ambient.clip = MakeAmbientPad("cave_pad", 4.0f);
            _ambient.Play();
        }

        public bool ToggleMute()
        {
            Muted = !Muted;
            ApplyAudioLevels(_masterVolume, Muted);
            return Muted;
        }

        private float _masterVolume = 0.8f;

        public void ApplyAudioLevels(float masterVolume, bool muted)
        {
            _masterVolume = Mathf.Clamp01(masterVolume);
            Muted = muted;
            if (_source != null)
            {
                _source.volume = 0.45f * _masterVolume;
                _source.mute = Muted;
            }
            if (_ambient != null)
            {
                _ambient.volume = 0.08f * _masterVolume;
                _ambient.mute = Muted;
            }
        }

        public void Play(string id, float pitchJitter = 0.06f)
        {
            if (Muted || _source == null || !_clips.TryGetValue(id, out var clip))
                return;
            _source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _source.PlayOneShot(clip);
        }

        private static AudioClip MakeAmbientPad(string name, float duration)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float lfo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                float tone = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.50f
                           + Mathf.Sin(2f * Mathf.PI * 164.81f * t) * 0.30f
                           + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.20f;
                data[i] = tone * lfo * 0.16f;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeSweep(string name, float duration, float fStart, float fEnd, float gain, float noiseMix)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[count];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f);
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Lerp(tone, noise, noiseMix) * env * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeChord(string name, float duration, float[] freqs, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Pow(1f - t, 1.8f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * i / SampleRate);
                data[i] = (sum / freqs.Length) * env * gain;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeArpeggio(string name, float[] notes, float noteLen, float gain)
        {
            int perNote = Mathf.CeilToInt(SampleRate * noteLen);
            int total = perNote * notes.Length;
            var data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                for (int i = 0; i < perNote; i++)
                {
                    float t = (float)i / perNote;
                    float env = Mathf.Sin(t * Mathf.PI);
                    data[n * perNote + i] = Mathf.Sin(2f * Mathf.PI * notes[n] * i / SampleRate) * env * gain;
                }
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
