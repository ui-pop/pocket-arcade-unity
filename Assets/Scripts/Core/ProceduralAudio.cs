using System.Collections.Generic;
using UnityEngine;

namespace PocketArcade.Core
{
    public enum SfxType
    {
        Click,
        Place,
        LineClear,
        Merge,
        Bumper,
        Flipper,
        Launch,
        Coin,
        Jump,
        Alert,
        Caught,
        Win,
        GameOver,
        Error
    }

    /// <summary>
    /// Procedural sound-effect synthesizer so every minigame has crisp audio without external audio files.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private AudioSource _sfxSource;
        private readonly Dictionary<SfxType, AudioClip> _clips = new Dictionary<SfxType, AudioClip>();
        private const int SampleRate = 44100;

        public bool IsMuted
        {
            get => SaveManager.IsMuted;
            set
            {
                SaveManager.IsMuted = value;
                if (_sfxSource != null) _sfxSource.mute = value;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.mute = SaveManager.IsMuted;
            BuildAllClips();
        }

        public void Play(SfxType type, float volume = 0.65f, float pitchJitter = 0.04f)
        {
            if (IsMuted || _sfxSource == null) return;
            if (_clips.TryGetValue(type, out AudioClip clip) && clip != null)
            {
                _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
                _sfxSource.PlayOneShot(clip, volume);
            }
        }

        private void BuildAllClips()
        {
            _clips[SfxType.Click] = CreateTone("Click", 680f, 920f, 0.055f, Wave.Sine, 0.35f);
            _clips[SfxType.Place] = CreateTone("Place", 320f, 480f, 0.08f, Wave.Triangle, 0.45f);
            _clips[SfxType.LineClear] = CreateArpeggio("LineClear", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.065f, Wave.Triangle, 0.45f);
            _clips[SfxType.Merge] = CreateTone("Merge", 420f, 880f, 0.14f, Wave.Sine, 0.5f);
            _clips[SfxType.Bumper] = CreateTone("Bumper", 740f, 260f, 0.11f, Wave.Square, 0.32f);
            _clips[SfxType.Flipper] = CreateTone("Flipper", 220f, 520f, 0.06f, Wave.Triangle, 0.4f);
            _clips[SfxType.Launch] = CreateTone("Launch", 160f, 640f, 0.22f, Wave.Saw, 0.3f);
            _clips[SfxType.Coin] = CreateArpeggio("Coin", new[] { 987.77f, 1318.51f }, 0.08f, Wave.Sine, 0.5f);
            _clips[SfxType.Jump] = CreateTone("Jump", 280f, 620f, 0.14f, Wave.Sine, 0.4f);
            _clips[SfxType.Alert] = CreateArpeggio("Alert", new[] { 880f, 660f, 880f }, 0.07f, Wave.Square, 0.32f);
            _clips[SfxType.Caught] = CreateTone("Caught", 320f, 90f, 0.32f, Wave.Saw, 0.4f);
            _clips[SfxType.Win] = CreateArpeggio("Win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f }, 0.09f, Wave.Triangle, 0.5f);
            _clips[SfxType.GameOver] = CreateArpeggio("GameOver", new[] { 440f, 392f, 349.23f, 261.63f }, 0.14f, Wave.Triangle, 0.45f);
            _clips[SfxType.Error] = CreateTone("Error", 190f, 140f, 0.15f, Wave.Square, 0.35f);
        }

        private enum Wave { Sine, Square, Triangle, Saw }

        private static AudioClip CreateTone(string clipName, float startFreq, float endFreq, float duration, Wave wave, float amp)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += freq / SampleRate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 8f)) * (1f - t);
                if (t > 0.125f) env = 1f - t;
                data[i] = SampleWave(wave, phase) * amp * env;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggio(string clipName, float[] notes, float noteDuration, Wave wave, float amp)
        {
            int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteDuration));
            int totalSamples = samplesPerNote * notes.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                float phase = 0f;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / samplesPerNote;
                    phase += freq / SampleRate;
                    float env = Mathf.Min(1f, t * 12f) * (1f - t * 0.85f);
                    data[n * samplesPerNote + i] = SampleWave(wave, phase) * amp * env;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float SampleWave(Wave wave, float phase)
        {
            float frac = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case Wave.Square:
                    return frac < 0.5f ? 1f : -1f;
                case Wave.Triangle:
                    return 4f * Mathf.Abs(frac - 0.5f) - 1f;
                case Wave.Saw:
                    return 2f * frac - 1f;
                default:
                    return Mathf.Sin(frac * Mathf.PI * 2f);
            }
        }
    }
}
