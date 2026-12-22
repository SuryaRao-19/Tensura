using System.Collections.Generic;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Zero-dependency procedural audio &amp; music engine for Tempest Origins.
    /// Provides 14 crisp offline SFX cues (incl. surface footsteps, shatter, coin, ui_click)
    /// and 3 distinct looping zone themes (cave, village, boss) with live master volume/mute.
    /// </summary>
    public sealed class ProceduralSfx : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private AudioSource _source;
        private AudioSource _music;
        private AudioSource _voice;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, AudioClip> _tracks = new Dictionary<string, AudioClip>();
        private string _activeTrack = string.Empty;
        private float musicGain = 1f;
        private float voiceGain = 1f;
        private float effectsGain = 1f;
        private float _masterVolume = 0.8f;

        public bool Muted { get; private set; }

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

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
            _clips["voice"] = MakeSweep("voice", 0.07f, 380f, 565f, 0.14f, noiseMix: 0.015f);
            _clips["veldora_low"] = MakeSweep("veldora_low", 0.065f, 176f, 124f, 0.15f, 0.03f);
            _clips["sage_chime"] = MakeSweep("sage_chime", 0.048f, 832f, 1220f, 0.075f, 0.005f);
            _clips["slime"] = MakeSweep("slime", 0.055f, 470f, 585f, 0.11f, 0.01f);
            _clips["ui_click"] = MakeSweep("ui_click", 0.045f, 820f, 1120f, 0.14f, noiseMix: 0.02f);
            _clips["coin"] = MakeArpeggio("coin", new[] { 987.77f, 1318.51f }, 0.055f, 0.18f);
            _clips["shatter"] = MakeSweep("shatter", 0.18f, 1480f, 420f, 0.26f, noiseMix: 0.65f);
            _clips["step_stone"] = MakeSweep("step_stone", 0.045f, 180f, 95f, 0.08f, noiseMix: 0.75f);
            _clips["step_grass"] = MakeSweep("step_grass", 0.055f, 360f, 220f, 0.07f, noiseMix: 0.90f);

            // Load rich multi-layered WAV BGM tracks from Resources/Audio/ (procedural fallback if missing)
            _tracks["menu"] = Resources.Load<AudioClip>("Audio/bgm_menu") ?? MakeTheme("bgm_menu", new[] { 220f, 261.63f, 329.63f, 392f }, 0.75f, pulse: false, warm: true);
            _tracks["cave"] = Resources.Load<AudioClip>("Audio/bgm_cave") ?? MakeTheme("bgm_cave", new[] { 110f, 164.81f, 220f, 329.63f }, 0.85f, pulse: false, warm: false);
            _tracks["village"] = Resources.Load<AudioClip>("Audio/bgm_village") ?? MakeTheme("bgm_village", new[] { 261.63f, 293.66f, 329.63f, 392f, 440f, 392f }, 0.55f, pulse: false, warm: true);
            _tracks["boss"] = Resources.Load<AudioClip>("Audio/bgm_boss") ?? MakeTheme("bgm_boss", new[] { 98f, 146.83f, 116.54f, 130.81f, 98f, 155.56f }, 0.34f, pulse: true, warm: false);
            _tracks["finale"] = Resources.Load<AudioClip>("Audio/bgm_finale") ?? MakeTheme("bgm_finale", new[] { 261.63f, 329.63f, 392f, 523.25f }, 0.65f, pulse: false, warm: true);

            _music = gameObject.AddComponent<AudioSource>();
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            var mixer = GameKernel.Instance?.Mixer;
            if (mixer != null)
            {
                void Route(AudioSource source, string name)
                {
                    var groups = mixer.FindMatchingGroups("Master/" + name);
                    if (groups.Length > 0) source.outputAudioMixerGroup = groups[0];
                }
                Route(_music, "Music");
                Route(_voice, "Voice");
                Route(_source, "Effects");
            }
            _music.loop = true;
            _music.spatialBlend = 0f;
            SetZoneMusic("sanctuary");
            ApplyAudioLevels(_masterVolume, Muted);
        }

        public static string ThemeKeyForZone(string zoneId)
        {
            if (zoneId == "menu") return "menu";
            if (zoneId == "finale") return "finale";
            if (zoneId == "tempest_square" || zoneId == "goblin_village" || zoneId == "jura_path" || zoneId == "wolf_glade") return "village";
            if (zoneId == "serpent_pit" || zoneId == "boss") return "boss";
            return "cave";
        }

        public void SetZoneMusic(string zoneId)
        {
            string key = ThemeKeyForZone(zoneId);
            if (_music == null || _activeTrack == key || !_tracks.TryGetValue(key, out var clip))
                return;
            _activeTrack = key;
            _music.clip = clip;
            _music.Play();
        }

        public bool ToggleMute()
        {
            Muted = !Muted;
            ApplyAudioLevels(_masterVolume, Muted);
            return Muted;
        }

        public void ApplySettings(TempestOrigins.Core.GameSettingsData data)
        {
            musicGain = data.MusicVolume;
            effectsGain = data.EffectsVolume;
            voiceGain = data.VoiceVolume;
            ApplyAudioLevels(data.MasterVolume, data.Muted);
        }

        public void ApplyAudioLevels(float masterVolume, bool muted)
        {
            _masterVolume = Mathf.Clamp01(masterVolume);
            Muted = muted;
            if (_source != null)
            {
                _source.volume = 0.45f * _masterVolume * effectsGain;
                _voice.volume = 0.45f * _masterVolume * voiceGain;
                _voice.mute = Muted;
                _source.mute = Muted;
            }
            if (_music != null)
            {
                _music.volume = 0.10f * _masterVolume * musicGain;
                _music.mute = Muted;
            }
        }

        public void Blip(string voice, char letter)
        {
            if (Muted || voiceGain <= 0 || !char.IsLetterOrDigit(letter)) return;
            if (voice != "veldora_low" && voice != "sage_chime" && voice != "slime") voice = "voice";
            _voice.pitch = 0.94f + (letter % 9) * 0.016f;
            _voice.PlayOneShot(_clips[voice], 0.7f);
        }

        public void Play(string id, float pitchJitter = 0.06f)
        {
            if (Muted || _source == null || !_clips.TryGetValue(id, out var clip))
                return;
            var channel = id == "voice" ? _voice : _source;
            channel.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            channel.PlayOneShot(clip);
        }

        private void OnDestroy()
        {
            foreach (var clip in _clips.Values) Destroy(clip);
            foreach (var clip in _tracks.Values) Destroy(clip);
        }

        private static AudioClip MakeTheme(string name, float[] notes, float noteLen, bool pulse, bool warm)
        {
            int perNote = Mathf.CeilToInt(SampleRate * noteLen);
            int total = perNote * notes.Length;
            var data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float f = notes[n];
                for (int i = 0; i < perNote; i++)
                {
                    float t = (float)i / perNote;
                    float absT = (float)(n * perNote + i) / SampleRate;
                    float env = pulse ? Mathf.Pow(1f - t, 1.4f) : Mathf.Sin(t * Mathf.PI);
                    float lead = Mathf.Sin(2f * Mathf.PI * f * absT) * 0.55f;
                    float fifth = Mathf.Sin(2f * Mathf.PI * (f * (warm ? 1.25f : 1.5f)) * absT) * 0.25f;
                    float drone = Mathf.Sin(2f * Mathf.PI * (pulse ? 55f : 110f) * absT) * 0.20f;
                    data[n * perNote + i] = (lead + fifth + drone) * env * 0.26f;
                }
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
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
                    data[n * perNote + i] = Mathf.Sin(2f * Mathf.PI * notes[n] * i / SampleRate) * Mathf.Sin(t * Mathf.PI) * gain;
                }
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
