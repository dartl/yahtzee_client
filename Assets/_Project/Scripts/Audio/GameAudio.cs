using System.Collections.Generic;
using UnityEngine;

namespace Yahtzee.Audio
{
    public sealed class GameAudio : MonoBehaviour
    {
        private const string SfxKey = "yahtzee.settings.sfx";
        private const string MusicKey = "yahtzee.settings.music";
        private const string SfxVolumeKey = "yahtzee.settings.sfx_volume";
        private const string MusicVolumeKey = "yahtzee.settings.music_volume";
        private const float MusicBaseVolume = 0.12f;
        private const float MuteEpsilon = 0.001f;

        public static GameAudio Instance { get; private set; }

        private AudioSource _sfx;
        private AudioSource _music;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private static bool _migrated;

        public static float SfxVolume
        {
            get
            {
                MigrateLegacyIfNeeded();
                return Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
            }
            set
            {
                MigrateLegacyIfNeeded();
                PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static float MusicVolume
        {
            get
            {
                MigrateLegacyIfNeeded();
                return Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
            }
            set
            {
                MigrateLegacyIfNeeded();
                PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                Ensure().ApplyMusicState();
            }
        }

        /// <summary>True when SFX volume is above mute.</summary>
        public static bool SfxEnabled
        {
            get => SfxVolume > MuteEpsilon;
            set => SfxVolume = value ? (SfxVolume > MuteEpsilon ? SfxVolume : 1f) : 0f;
        }

        /// <summary>True when music volume is above mute.</summary>
        public static bool MusicEnabled
        {
            get => MusicVolume > MuteEpsilon;
            set => MusicVolume = value ? (MusicVolume > MuteEpsilon ? MusicVolume : 1f) : 0f;
        }

        public static GameAudio Ensure()
        {
            if (Instance != null)
                return Instance;

            var existing = FindAnyObjectByType<GameAudio>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var host = new GameObject("GameAudio");
            DontDestroyOnLoad(host);
            return host.AddComponent<GameAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            MigrateLegacyIfNeeded();
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            PrewarmDiceClips();
            ApplyMusicState();
        }

        private void PrewarmDiceClips()
        {
            for (var variant = 0; variant < 4; variant++)
            {
                var trayKey = "dice_tray_" + variant;
                var clickKey = "dice_click_" + variant;
                if (!_clips.ContainsKey(trayKey))
                    _clips[trayKey] = BuildTrayHit(variant);
                if (!_clips.ContainsKey(clickKey))
                    _clips[clickKey] = BuildDiceClick(variant);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static void PlayUiClick()
        {
            Ensure().PlayBuilt("ui_click", () => BuildTone(740f, 0.04f, false, 0.55f), 0.18f);
        }

        public static void PlayDiceRoll()
        {
            PlayDiceTrayHit(0.7f);
        }

        public static void PlayDiceTrayHit(float strength)
        {
            var gain = Mathf.Clamp(strength, 0.25f, 1f);
            var variant = UnityEngine.Random.Range(0, 4);
            Ensure().PlayBuilt("dice_tray_" + variant, () => BuildTrayHit(variant), 0.28f + gain * 0.22f);
        }

        public static void PlayDiceClick(float strength)
        {
            var gain = Mathf.Clamp(strength, 0.2f, 1f);
            var variant = UnityEngine.Random.Range(0, 4);
            Ensure().PlayBuilt("dice_click_" + variant, () => BuildDiceClick(variant), 0.18f + gain * 0.2f);
        }

        public static void PlayScoreWrite()
        {
            Ensure().PlayBuilt("score", () => BuildTone(480f, 0.07f, false, 0.7f), 0.22f);
        }

        public static void PlayYahtzee()
        {
            Ensure().PlayBuilt("yahtzee", () => BuildChord(new[] { 523f, 659f, 784f }, 0.28f), 0.3f);
        }

        public static void PlayVictory()
        {
            Ensure().PlayBuilt("victory", () => BuildChord(new[] { 392f, 523f, 659f, 784f }, 0.42f), 0.28f);
        }

        public static void PlayDefeat()
        {
            Ensure().PlayBuilt("defeat", () => BuildTone(196f, 0.28f, true, 0.65f), 0.2f);
        }

        private static void MigrateLegacyIfNeeded()
        {
            if (_migrated)
                return;
            _migrated = true;

            if (!PlayerPrefs.HasKey(SfxVolumeKey) && PlayerPrefs.HasKey(SfxKey))
                PlayerPrefs.SetFloat(SfxVolumeKey, PlayerPrefs.GetInt(SfxKey, 1) != 0 ? 1f : 0f);

            if (!PlayerPrefs.HasKey(MusicVolumeKey) && PlayerPrefs.HasKey(MusicKey))
                PlayerPrefs.SetFloat(MusicVolumeKey, PlayerPrefs.GetInt(MusicKey, 1) != 0 ? 1f : 0f);

            PlayerPrefs.Save();
        }

        private void ApplyMusicState()
        {
            if (_music == null)
                return;

            var volume = MusicVolume;
            _music.volume = MusicBaseVolume * volume;

            if (volume <= MuteEpsilon)
            {
                _music.Stop();
                return;
            }

            if (_music.clip == null)
                _music.clip = BuildAmbientLoop();

            if (!_music.isPlaying)
                _music.Play();
        }

        private void PlayBuilt(string key, System.Func<AudioClip> builder, float volume)
        {
            var master = SfxVolume;
            if (master <= MuteEpsilon || _sfx == null)
                return;

            if (!_clips.TryGetValue(key, out var clip) || clip == null)
            {
                clip = builder();
                _clips[key] = clip;
            }

            _sfx.PlayOneShot(clip, volume * master);
        }

        private static AudioClip BuildAmbientLoop()
        {
            const int rate = 22050;
            const float seconds = 6f;
            var samples = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[samples];
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)rate;
                var pad = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.12f
                          + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.08f;
                var breathe = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (t / seconds));
                data[i] = pad * breathe * 0.35f;
            }

            var clip = AudioClip.Create("ambient", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildTrayHit(int variant)
        {
            const int rate = 22050;
            const float seconds = 0.11f;
            var samples = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[samples];
            var bodyHz = 148f + variant * 17f;
            var knockHz = 310f + variant * 23f;
            var seed = 17 + variant * 13;
            var low = 0f;
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)rate;
                var noise = HashNoise(i + seed);
                low = low * 0.72f + noise * 0.28f;
                var attack = Mathf.Exp(-t * 38f);
                var wood = Mathf.Sin(2f * Mathf.PI * bodyHz * t) * Mathf.Exp(-t * 22f);
                var knock = Mathf.Sin(2f * Mathf.PI * knockHz * t) * Mathf.Exp(-t * 46f);
                data[i] = Mathf.Clamp(low * attack * 0.55f + wood * 0.42f + knock * 0.18f, -1f, 1f);
            }

            var clip = AudioClip.Create("dice_tray", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildDiceClick(int variant)
        {
            const int rate = 22050;
            const float seconds = 0.045f;
            var samples = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[samples];
            var hz = 1180f + variant * 140f;
            var seed = 41 + variant * 9;
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)rate;
                var env = Mathf.Exp(-t * 90f);
                var click = Mathf.Sin(2f * Mathf.PI * hz * t) * env * 0.34f;
                var chip = HashNoise(i + seed) * env * 0.46f;
                data[i] = Mathf.Clamp(click + chip, -1f, 1f);
            }

            var clip = AudioClip.Create("dice_click", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float HashNoise(int index)
        {
            var n = (index * 1103515245 + 12345) & 0x7fffffff;
            return n / 1073741824f - 1f;
        }

        private static AudioClip BuildTone(float hz, float seconds, bool fall, float gain)
        {
            var rate = 22050;
            var samples = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[samples];
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)rate;
                var freq = fall ? hz * (1f - 0.45f * (i / (float)samples)) : hz;
                var envelope = Mathf.Exp(-i / (rate * seconds * 0.45f));
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * gain;
            }

            var clip = AudioClip.Create("tone", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildChord(float[] hz, float seconds)
        {
            var rate = 22050;
            var samples = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[samples];
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)rate;
                var envelope = Mathf.Clamp01(1.15f - i / (float)samples);
                var sample = 0f;
                for (var n = 0; n < hz.Length; n++)
                    sample += Mathf.Sin(2f * Mathf.PI * hz[n] * t);
                data[i] = sample / hz.Length * envelope * 0.7f;
            }

            var clip = AudioClip.Create("chord", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
