using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Presentation
{
    /// <summary>
    /// Synthesizes procedural arcade audio clips with smooth fade envelopes and routes
    /// volume through a persistent gain layer (ready to attach an AudioMixer later).
    /// </summary>
    public sealed class ProceduralAudioService : MonoBehaviour, IAudioService
    {
        private const string MusicVolKey = "SpaceRace.Audio.MusicVol";
        private const string SfxVolKey = "SpaceRace.Audio.SfxVol";
        private const int SampleRate = 44100;

        private ISaveRepository _save;
        private AudioSource _sfxSource;
        private AudioSource _musicSource;

        private AudioClip _flipUpClip;
        private AudioClip _flipDownClip;
        private AudioClip _crashClip;
        private AudioClip _winClip;
        private AudioClip _uiClickClip;
        private AudioClip _ambientClip;

        private float _musicVolume = 0.65f;
        private float _sfxVolume = 0.80f;
        private bool _pausedDuck;

        public float MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Mathf.Clamp01(value);
                _save?.SetFloat(MusicVolKey, _musicVolume);
                ApplyVolumes();
            }
        }

        public float SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Mathf.Clamp01(value);
                _save?.SetFloat(SfxVolKey, _sfxVolume);
                ApplyVolumes();
            }
        }

        public void Initialize(ISaveRepository saveRepository)
        {
            _save = saveRepository;
            _musicVolume = _save != null ? Mathf.Clamp01(_save.GetFloat(MusicVolKey, 0.65f)) : 0.65f;
            _sfxVolume = _save != null ? Mathf.Clamp01(_save.GetFloat(SfxVolKey, 0.80f)) : 0.80f;

            EnsureSources();
            BuildClips();
            ApplyVolumes();

            if (_musicSource != null && _ambientClip != null && !_musicSource.isPlaying)
            {
                _musicSource.clip = _ambientClip;
                _musicSource.loop = true;
                _musicSource.Play();
            }
        }

        public void PlayFlip(bool upward)
        {
            if (_sfxSource == null) return;
            AudioClip clip = upward ? _flipUpClip : _flipDownClip;
            if (clip == null) return;
            _sfxSource.pitch = Random.Range(0.95f, 1.05f);
            _sfxSource.PlayOneShot(clip, _sfxVolume * 0.55f);
        }

        public void PlayCrash()
        {
            if (_sfxSource == null || _crashClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_crashClip, _sfxVolume * 0.9f);
        }

        public void PlayWin()
        {
            if (_sfxSource == null || _winClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_winClip, _sfxVolume * 0.85f);
        }

        public void PlayUiClick()
        {
            if (_sfxSource == null || _uiClickClip == null) return;
            _sfxSource.pitch = Random.Range(0.96f, 1.04f);
            _sfxSource.PlayOneShot(_uiClickClip, _sfxVolume * 0.6f);
        }

        public void SetPausedDuck(bool paused)
        {
            _pausedDuck = paused;
            ApplyVolumes();
        }

        private void EnsureSources()
        {
            if (_sfxSource == null)
            {
                var sfxGo = new GameObject("SFX_Source");
                sfxGo.transform.SetParent(transform, false);
                _sfxSource = sfxGo.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;
            }

            if (_musicSource == null)
            {
                var musicGo = new GameObject("Ambient_Source");
                musicGo.transform.SetParent(transform, false);
                _musicSource = musicGo.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.spatialBlend = 0f;
                _musicSource.loop = true;
            }
        }

        private void ApplyVolumes()
        {
            float duckFactor = _pausedDuck ? 0.5f : 1f;
            if (_musicSource != null)
            {
                _musicSource.volume = _musicVolume * 0.35f * duckFactor;
            }
            if (_sfxSource != null)
            {
                _sfxSource.volume = _sfxVolume;
            }
        }

        private void BuildClips()
        {
            if (_flipUpClip != null) return;

            _flipUpClip = CreateSweepClip("SFX_FlipUp", 0.065f, 520f, 880f, 0.30f);
            _flipDownClip = CreateSweepClip("SFX_FlipDown", 0.065f, 440f, 290f, 0.25f);
            _uiClickClip = CreateNoiseBurstClip("SFX_UiClick", 0.025f, 0.25f);
            _crashClip = CreateCrashClip("SFX_Crash", 0.36f);
            _winClip = CreateTriadClip("SFX_Win", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f);
            _ambientClip = CreateAmbientBedClip("Music_NeonBed", 6.0f);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float startHz, float endHz, float gain)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = FadeEnvelope(i, count) * (1f - t * 0.7f);
                data[i] = Mathf.Sin(phase) * env * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurstClip(string name, float duration, float gain)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            var rng = new System.Random(1337);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.35f);
                data[i] = lp * FadeEnvelope(i, count) * (1f - t) * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCrashClip(string name, float duration)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            var rng = new System.Random(4242);
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float thumpFreq = Mathf.Lerp(150f, 38f, t);
                phase += 2f * Mathf.PI * thumpFreq / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.22f);
                float env = FadeEnvelope(i, count) * Mathf.Pow(1f - t, 1.5f);
                data[i] = (Mathf.Sin(phase) * 0.55f + lp * 0.45f) * env * 0.7f;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTriadClip(string name, float[] notesHz, float noteDuration)
        {
            int samplesPerNote = Mathf.CeilToInt(noteDuration * SampleRate);
            int total = samplesPerNote * notesHz.Length;
            var data = new float[total];

            for (int n = 0; n < notesHz.Length; n++)
            {
                float phase = 0f;
                int offset = n * samplesPerNote;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / samplesPerNote;
                    phase += 2f * Mathf.PI * notesHz[n] / SampleRate;
                    float env = FadeEnvelope(i, samplesPerNote) * (1f - t * 0.4f);
                    float wave = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.15f;
                    data[offset + i] = wave * env * 0.42f;
                }
            }

            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientBedClip(string name, float duration)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            float p1 = 0f;
            float p2 = 0f;
            float p3 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float swell = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI);
                p1 += 2f * Mathf.PI * 65.41f / SampleRate;   // C2
                p2 += 2f * Mathf.PI * 98.00f / SampleRate;   // G2
                p3 += 2f * Mathf.PI * 130.81f / SampleRate;  // C3
                float sample = (Mathf.Sin(p1) * 0.45f + Mathf.Sin(p2) * 0.30f + Mathf.Sin(p3) * 0.20f) * swell * 0.25f;
                data[i] = sample;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float FadeEnvelope(int index, int totalCount)
        {
            int fadeSamples = Mathf.Min(totalCount / 4, Mathf.CeilToInt(0.005f * SampleRate));
            if (fadeSamples <= 0) return 1f;
            if (index < fadeSamples) return (float)index / fadeSamples;
            int fromEnd = totalCount - 1 - index;
            if (fromEnd < fadeSamples) return (float)fromEnd / fadeSamples;
            return 1f;
        }
    }
}

