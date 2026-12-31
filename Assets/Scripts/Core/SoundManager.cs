using System.Collections.Generic;
using UnityEngine;

namespace PawsAndPanic
{
    public enum SfxType
    {
        CatFootstep,
        Jump,
        DoubleJump,
        LandingThud,
        PawSwipe,
        Dash,
        Roll,
        GearPickup,
        CatnipBoost,
        CatnipShieldBlock,
        EnemyMove,
        EnemyAttack,
        ChickenSquawk,
        DogBark,
        EnemyHit,
        EnemyDefeat,
        PlayerHurt,
        FishPickup,
        HeartPickup,
        DoorUnlock,
        PortalActivate,
        SpringBounce,
        Checkpoint,
        BossRoar,
        Fireball,
        BossDefeat,
        Victory,
        GameOver,
        CatMeowAlert,
        DimensionalCrack,
        PortalHum,
        PortalPull,
        FlashTransition,
        TitleReveal,
        DialogueBlip
    }

    public enum MusicTrack
    {
        None,
        Menu,
        CutsceneCozy,
        Dungeon,
        Boss
    }

    /// <summary>
    /// Procedural retro-fantasy audio synthesizer for PAWS & PANIC.
    /// Provides all 12 required SFX categories, layered peaceful/mysterious/boss BGM,
    /// continuous underground Dungeon Ambience, anti-spam throttling, and Settings volume controls.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        private AudioSource _ambienceSource;
        private readonly Dictionary<SfxType, AudioClip> _sfxClips = new Dictionary<SfxType, AudioClip>();
        private readonly Dictionary<MusicTrack, AudioClip> _bgmClips = new Dictionary<MusicTrack, AudioClip>();
        private readonly Dictionary<SfxType, float> _lastPlayedTime = new Dictionary<SfxType, float>();
        private AudioClip _dungeonAmbienceClip;
        private MusicTrack _currentTrack = MusicTrack.None;

        public float MasterVolume { get; private set; } = 0.85f;
        public float BgmVolume { get; private set; } = 0.65f;
        public float SfxVolume { get; private set; } = 0.80f;
        public float AmbienceVolume { get; private set; } = 0.55f;
        public bool IsMuted { get; private set; }

        private const int SampleRate = 22050;
        private const string PrefMaster = "Audio_Master";
        private const string PrefBgm = "Audio_Bgm";
        private const string PrefSfx = "Audio_Sfx";
        private const string PrefAmbience = "Audio_Ambience";
        private const string PrefMuted = "Audio_Muted";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;

            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.playOnAwake = false;
            _ambienceSource.loop = true;

            LoadSavedAudioSettings();
            BuildAllClips();
            ApplyVolumes();
        }

        private void LoadSavedAudioSettings()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMaster, 0.85f));
            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgm, 0.65f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfx, 0.80f));
            AmbienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefAmbience, 0.55f));
            IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
        }

        private void ApplyVolumes()
        {
            AudioListener.volume = IsMuted ? 0f : MasterVolume;
            if (_sfxSource != null) _sfxSource.volume = 0.62f * SfxVolume;
            if (_bgmSource != null) _bgmSource.volume = 0.28f * BgmVolume;
            if (_ambienceSource != null) _ambienceSource.volume = 0.26f * AmbienceVolume;
        }

        public void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMaster, MasterVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetBgmVolume(float value)
        {
            BgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefBgm, BgmVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfx, SfxVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetAmbienceVolume(float value)
        {
            AmbienceVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefAmbience, AmbienceVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(PrefMuted, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void PlaySfx(SfxType type, float volumeScale = 1f, float pitchSpread = 0.06f)
        {
            if (_sfxSource == null || !_sfxClips.TryGetValue(type, out var clip)) return;
            _sfxSource.pitch = Random.Range(1f - pitchSpread, 1f + pitchSpread);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp(volumeScale, 0.05f, 1.25f));
        }

        /// <summary>
        /// Rate-limited SFX playback so repetitive cues (footsteps, enemy scurry) stay subtle and never overlap harshly.
        /// </summary>
        public void PlaySfxThrottled(SfxType type, float minIntervalSeconds, float volumeScale = 1f, float pitchSpread = 0.10f)
        {
            float now = Time.unscaledTime;
            if (_lastPlayedTime.TryGetValue(type, out float last) && (now - last) < minIntervalSeconds)
            {
                return;
            }
            _lastPlayedTime[type] = now;
            PlaySfx(type, volumeScale, pitchSpread);
        }

        public void PlayMusic(MusicTrack track)
        {
            if (_currentTrack == track && _bgmSource != null && _bgmSource.isPlaying) return;
            _currentTrack = track;
            if (_bgmSource == null) return;

            if (track == MusicTrack.None || !_bgmClips.TryGetValue(track, out var clip))
            {
                _bgmSource.Stop();
                return;
            }

            _bgmSource.clip = clip;
            _bgmSource.Play();
        }

        public void SetDungeonAmbience(bool active)
        {
            if (_ambienceSource == null || _dungeonAmbienceClip == null) return;
            if (active)
            {
                if (_ambienceSource.clip != _dungeonAmbienceClip)
                {
                    _ambienceSource.clip = _dungeonAmbienceClip;
                }
                if (!_ambienceSource.isPlaying)
                {
                    _ambienceSource.Play();
                }
            }
            else if (_ambienceSource.isPlaying)
            {
                _ambienceSource.Stop();
            }
        }

        private void BuildAllClips()
        {
            // 1. Cat movement & combat SFX
            _sfxClips[SfxType.CatFootstep] = SynthSweep("CatFootstep", 0.048f, 210f, 95f, WaveType.NoiseMix, 0.18f);
            _sfxClips[SfxType.Jump] = SynthSweep("Jump", 0.13f, 260f, 620f, WaveType.Triangle, 0.34f);
            _sfxClips[SfxType.DoubleJump] = SynthSweep("DoubleJump", 0.13f, 420f, 880f, WaveType.Triangle, 0.36f);
            _sfxClips[SfxType.LandingThud] = SynthSweep("LandingThud", 0.11f, 155f, 58f, WaveType.NoiseMix, 0.32f);
            _sfxClips[SfxType.PawSwipe] = SynthSweep("PawSwipe", 0.10f, 560f, 170f, WaveType.NoiseMix, 0.34f);
            _sfxClips[SfxType.Dash] = SynthSweep("Dash", 0.12f, 340f, 760f, WaveType.NoiseMix, 0.30f);
            _sfxClips[SfxType.Roll] = SynthSweep("Roll", 0.15f, 240f, 440f, WaveType.Triangle, 0.32f);
            _sfxClips[SfxType.PlayerHurt] = SynthSweep("PlayerHurt", 0.24f, 320f, 95f, WaveType.Saw, 0.42f);

            // 2. Enemy movement & attacks
            _sfxClips[SfxType.EnemyMove] = SynthSweep("EnemyMove", 0.075f, 165f, 115f, WaveType.Triangle, 0.18f);
            _sfxClips[SfxType.EnemyAttack] = SynthSweep("EnemyAttack", 0.16f, 410f, 145f, WaveType.Saw, 0.34f);
            _sfxClips[SfxType.ChickenSquawk] = SynthArp("ChickenSquawk", new[] { 680f, 890f, 620f }, 0.048f, WaveType.Square, 0.28f);
            _sfxClips[SfxType.DogBark] = SynthSweep("DogBark", 0.16f, 250f, 115f, WaveType.NoiseMix, 0.38f);
            _sfxClips[SfxType.EnemyHit] = SynthSweep("EnemyHit", 0.10f, 240f, 115f, WaveType.Square, 0.38f);
            _sfxClips[SfxType.EnemyDefeat] = SynthArp("EnemyDefeat", new[] { 330f, 440f, 660f }, 0.055f, WaveType.Triangle, 0.34f);

            // 3. Collectibles, Catnip, Doors, Portals & World SFX
            _sfxClips[SfxType.FishPickup] = SynthArp("FishPickup", new[] { 587f, 880f }, 0.06f, WaveType.Triangle, 0.38f);
            _sfxClips[SfxType.HeartPickup] = SynthArp("HeartPickup", new[] { 523f, 659f, 784f, 1046f }, 0.07f, WaveType.Triangle, 0.40f);
            _sfxClips[SfxType.GearPickup] = SynthArp("GearPickup", new[] { 440f, 554f, 659f, 880f, 1108f }, 0.075f, WaveType.Triangle, 0.42f);
            _sfxClips[SfxType.CatnipBoost] = SynthArp("CatnipBoost", new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.058f, WaveType.Triangle, 0.38f);
            _sfxClips[SfxType.CatnipShieldBlock] = SynthArp("CatnipShieldBlock", new[] { 784f, 1046f, 1318f }, 0.05f, WaveType.Triangle, 0.40f);
            _sfxClips[SfxType.DoorUnlock] = SynthArp("DoorUnlock", new[] { 220f, 330f, 440f, 659f }, 0.075f, WaveType.Triangle, 0.40f);
            _sfxClips[SfxType.PortalActivate] = SynthSweep("PortalActivate", 0.55f, 220f, 940f, WaveType.Triangle, 0.40f);
            _sfxClips[SfxType.SpringBounce] = SynthSweep("SpringBounce", 0.20f, 180f, 900f, WaveType.Triangle, 0.40f);
            _sfxClips[SfxType.Checkpoint] = SynthArp("Checkpoint", new[] { 440f, 554f, 659f, 880f }, 0.08f, WaveType.Triangle, 0.36f);

            // 4. Boss & Cutscene SFX
            _sfxClips[SfxType.BossRoar] = SynthSweep("BossRoar", 0.48f, 160f, 58f, WaveType.NoiseMix, 0.50f);
            _sfxClips[SfxType.Fireball] = SynthSweep("Fireball", 0.18f, 480f, 140f, WaveType.NoiseMix, 0.38f);
            _sfxClips[SfxType.BossDefeat] = SynthArp("BossDefeat", new[] { 262f, 330f, 392f, 523f, 659f, 784f }, 0.11f, WaveType.Triangle, 0.42f);
            _sfxClips[SfxType.Victory] = SynthArp("Victory", new[] { 523f, 659f, 784f, 659f, 784f, 1046f }, 0.12f, WaveType.Triangle, 0.44f);
            _sfxClips[SfxType.GameOver] = SynthArp("GameOver", new[] { 392f, 349f, 311f, 262f }, 0.18f, WaveType.Triangle, 0.35f);
            _sfxClips[SfxType.CatMeowAlert] = SynthArp("CatMeowAlert", new[] { 620f, 840f, 760f }, 0.065f, WaveType.Triangle, 0.36f);
            _sfxClips[SfxType.DimensionalCrack] = SynthCrack("DimensionalCrack");
            _sfxClips[SfxType.PortalHum] = SynthSweep("PortalHum", 0.95f, 150f, 520f, WaveType.Triangle, 0.34f);
            _sfxClips[SfxType.PortalPull] = SynthSweep("PortalPull", 0.85f, 240f, 1180f, WaveType.NoiseMix, 0.40f);
            _sfxClips[SfxType.FlashTransition] = SynthSweep("FlashTransition", 0.45f, 960f, 220f, WaveType.Triangle, 0.38f);
            _sfxClips[SfxType.TitleReveal] = SynthArp("TitleReveal", new[] { 262f, 330f, 392f, 523f, 659f }, 0.10f, WaveType.Triangle, 0.44f);
            _sfxClips[SfxType.DialogueBlip] = SynthSweep("DialogueBlip", 0.045f, 540f, 660f, WaveType.Triangle, 0.22f);

            // 5. Looping Background Music (Peaceful House vs Mysterious Adventurous Dungeon vs Boss)
            _bgmClips[MusicTrack.Menu] = SynthMelody("MenuBGM",
                new[] { 262f, 330f, 392f, 523f, 440f, 392f, 330f, 294f, 262f, 294f, 330f, 392f, 330f, 294f, 262f, 0f },
                0.30f, WaveType.Triangle, 0.24f);

            _bgmClips[MusicTrack.CutsceneCozy] = SynthMelody("CutsceneCozyBGM",
                new[] { 262f, 330f, 392f, 330f, 294f, 349f, 440f, 349f, 262f, 330f, 392f, 523f, 392f, 330f, 294f, 0f },
                0.42f, WaveType.Sine, 0.22f);

            _bgmClips[MusicTrack.Dungeon] = SynthMelody("DungeonBGM",
                new[] { 220f, 262f, 330f, 294f, 220f, 262f, 392f, 330f, 196f, 247f, 294f, 330f, 294f, 262f, 247f, 196f },
                0.26f, WaveType.Triangle, 0.20f);

            _bgmClips[MusicTrack.Boss] = SynthMelody("BossBGM",
                new[] { 147f, 147f, 220f, 196f, 175f, 165f, 147f, 131f, 147f, 220f, 262f, 247f, 220f, 196f, 175f, 165f },
                0.17f, WaveType.Saw, 0.20f);

            // 6. Continuous Underground Dungeon Ambience (subtle cavern airflow + crystal resonance + distant water drips)
            _dungeonAmbienceClip = SynthDungeonAmbience("DungeonAmbienceLoop", 8.0f);
        }

        private enum WaveType { Sine, Square, Triangle, Saw, NoiseMix }

        private static float SampleWave(float phase, WaveType type, ref uint rngState)
        {
            float p = phase - Mathf.Floor(phase);
            switch (type)
            {
                case WaveType.Sine:
                    return Mathf.Sin(p * Mathf.PI * 2f);
                case WaveType.Square:
                    return p < 0.5f ? 0.72f : -0.72f;
                case WaveType.Triangle:
                    return 1f - 4f * Mathf.Abs(p - 0.5f);
                case WaveType.Saw:
                    return 2f * p - 1f;
                case WaveType.NoiseMix:
                    rngState = rngState * 1664525u + 1013904223u;
                    float noise = ((rngState >> 16) / 32768f) - 1f;
                    float tone = p < 0.5f ? 1f : -1f;
                    return tone * 0.52f + noise * 0.48f;
                default:
                    return Mathf.Sin(p * Mathf.PI * 2f);
            }
        }

        private static AudioClip SynthSweep(string name, float duration, float startFreq, float endFreq, WaveType wave, float amp)
        {
            int count = Mathf.Max(64, (int)(SampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;
            uint rng = 1234567u;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += freq / SampleRate;
                float env = (1f - t) * Mathf.Clamp01(t * 25f);
                data[i] = SampleWave(phase, wave, ref rng) * amp * env;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthCrack(string name)
        {
            float duration = 0.42f;
            int count = (int)(SampleRate * duration);
            float[] data = new float[count];
            uint rng = 777331u;
            float[] snapTimes = { 0.01f, 0.13f, 0.24f };
            float[] snapFreqs = { 2100f, 1450f, 2600f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int s = 0; s < snapTimes.Length; s++)
                {
                    float dt = t - snapTimes[s];
                    if (dt >= 0f && dt < 0.11f)
                    {
                        float env = Mathf.Exp(-dt * 42f);
                        rng = rng * 1664525u + 1013904223u;
                        float noise = ((rng >> 16) / 32768f) - 1f;
                        float glass = Mathf.Sin(dt * snapFreqs[s] * Mathf.PI * 2f);
                        sum += (noise * 0.65f + glass * 0.35f) * env;
                    }
                }
                data[i] = Mathf.Clamp(sum * 0.55f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthArp(string name, float[] notes, float noteDur, WaveType wave, float amp)
        {
            int perNote = Mathf.Max(64, (int)(SampleRate * noteDur));
            int total = perNote * notes.Length;
            float[] data = new float[total];
            float phase = 0f;
            uint rng = 987654u;

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)perNote;
                    if (freq > 1f)
                    {
                        phase += freq / SampleRate;
                        float env = Mathf.Clamp01(t * 18f) * (1f - t * 0.85f);
                        data[n * perNote + i] = SampleWave(phase, wave, ref rng) * amp * env;
                    }
                }
            }

            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthMelody(string name, float[] notes, float stepDur, WaveType wave, float amp)
        {
            int perNote = Mathf.Max(64, (int)(SampleRate * stepDur));
            int total = perNote * notes.Length;
            float[] data = new float[total];
            float phase = 0f;
            float bassPhase = 0f;
            uint rng = 424242u;

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                float bassFreq = freq > 1f ? freq * 0.5f : 110f;
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)perNote;
                    float env = Mathf.Clamp01(t * 14f) * (1f - t * 0.6f);
                    float lead = 0f;
                    if (freq > 1f)
                    {
                        phase += freq / SampleRate;
                        lead = SampleWave(phase, wave, ref rng) * env;
                    }
                    bassPhase += bassFreq / SampleRate;
                    float bass = SampleWave(bassPhase, WaveType.Sine, ref rng) * 0.45f * (1f - t * 0.3f);
                    data[n * perNote + i] = (lead * 0.65f + bass * 0.35f) * amp;
                }
            }

            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthDungeonAmbience(string name, float duration)
        {
            int count = (int)(SampleRate * duration);
            float[] data = new float[count];
            uint rng = 3141592u;
            float lpNoise = 0f;
            float[] dripTimes = { 1.35f, 3.80f, 6.25f };
            float[] dripFreqs = { 760f, 920f, 640f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Gentle low-passed cavern wind
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng >> 16) / 32768f) - 1f;
                lpNoise = lpNoise * 0.988f + white * 0.012f;
                float breezeSwirl = 0.65f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f / duration);

                // Subtle mystical underground crystal drone (A2 + E3 softly pulsing)
                float drone = (Mathf.Sin(t * 110f * Mathf.PI * 2f) * 0.55f +
                               Mathf.Sin(t * 164.81f * Mathf.PI * 2f) * 0.35f) * 0.075f * breezeSwirl;

                // Soft sporadic cavern water drips
                float drips = 0f;
                for (int d = 0; d < dripTimes.Length; d++)
                {
                    float dt = t - dripTimes[d];
                    if (dt >= 0f && dt < 0.16f)
                    {
                        float f = dripFreqs[d] + dt * 1650f;
                        float env = Mathf.Exp(-dt * 28f) * Mathf.Clamp01(dt * 80f);
                        drips += Mathf.Sin(dt * f * Mathf.PI * 2f) * env * 0.16f;
                    }
                }

                // Seamless loop fade at edges
                float loopEnv = 1f;
                if (t < 0.15f) loopEnv = t / 0.15f;
                else if (t > duration - 0.15f) loopEnv = (duration - t) / 0.15f;

                data[i] = Mathf.Clamp((lpNoise * 0.55f * breezeSwirl + drone + drips) * loopEnv, -0.8f, 0.8f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
