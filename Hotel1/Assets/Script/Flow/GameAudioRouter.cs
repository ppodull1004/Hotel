using System;
using UnityEngine;

namespace Hotel1.Flow
{
    /// <summary>
    /// Central audio routing and procedural menu/UI cue provider.
    /// Designed so PHASE E BGM/SFX clips can subscribe to EffectiveBgmVolume / EffectiveSfxVolume directly.
    /// </summary>
    public sealed class GameAudioRouter : MonoBehaviour
    {
        public static GameAudioRouter Instance { get; private set; }

        public static float MasterVolume => _masterVolume;
        public static float BgmVolume => _bgmVolume;
        public static float SfxVolume => _sfxVolume;
        public static float EffectiveBgmVolume => _masterVolume * _bgmVolume;
        public static float EffectiveSfxVolume => _masterVolume * _sfxVolume;

        public static event Action VolumesChanged;

        private static float _masterVolume = 0.85f;
        private static float _bgmVolume = 0.70f;
        private static float _sfxVolume = 0.85f;

        private AudioSource _bgmSource;
        private AudioSource _uiSfxSource;
        private AudioClip _ambientClip;
        private AudioClip _hoverClip;
        private AudioClip _clickClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureSources();
            ApplyVolumesInternal();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void SetVolumes(float master, float bgm, float sfx)
        {
            _masterVolume = Mathf.Clamp01(master);
            _bgmVolume = Mathf.Clamp01(bgm);
            _sfxVolume = Mathf.Clamp01(sfx);
            AudioListener.volume = _masterVolume;
            if (Instance != null)
            {
                Instance.ApplyVolumesInternal();
            }
            VolumesChanged?.Invoke();
        }

        public void SetMenuAmbienceActive(bool active)
        {
            EnsureSources();
            if (_bgmSource == null) return;

            if (active)
            {
                if (!_bgmSource.isPlaying)
                {
                    _bgmSource.clip = _ambientClip;
                    _bgmSource.loop = true;
                    _bgmSource.Play();
                }
                _bgmSource.volume = EffectiveBgmVolume * 0.24f;
            }
            else
            {
                // Keep a very faint room tone during intro/gameplay if BGM > 0, or lower smoothly.
                _bgmSource.volume = EffectiveBgmVolume * 0.08f;
            }
        }

        public static void PlayUiHover()
        {
            if (Instance == null) return;
            Instance.EnsureSources();
            if (Instance._uiSfxSource != null && Instance._hoverClip != null)
            {
                Instance._uiSfxSource.PlayOneShot(Instance._hoverClip, _sfxVolume * 0.35f);
            }
        }

        public static void PlayUiClick()
        {
            if (Instance == null) return;
            Instance.EnsureSources();
            if (Instance._uiSfxSource != null && Instance._clickClip != null)
            {
                Instance._uiSfxSource.PlayOneShot(Instance._clickClip, _sfxVolume * 0.55f);
            }
        }

        public static void PlaySfx(AudioSource source, AudioClip clip, float volumeScale = 1f)
        {
            if (source == null || clip == null) return;
            source.PlayOneShot(clip, Mathf.Clamp01(volumeScale) * _sfxVolume);
        }

        private void ApplyVolumesInternal()
        {
            AudioListener.volume = _masterVolume;
            if (_bgmSource != null && _bgmSource.isPlaying)
            {
                bool inMenu = GameFlowController.Instance != null &&
                              (GameFlowController.Instance.State == GameFlowState.MainMenu ||
                               GameFlowController.Instance.State == GameFlowState.Intro);
                _bgmSource.volume = EffectiveBgmVolume * (inMenu ? 0.24f : 0.08f);
            }
        }

        private void EnsureSources()
        {
            if (_bgmSource == null)
            {
                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.playOnAwake = false;
                _bgmSource.loop = true;
                _bgmSource.spatialBlend = 0f;
                _bgmSource.ignoreListenerPause = true;
            }
            if (_uiSfxSource == null)
            {
                _uiSfxSource = gameObject.AddComponent<AudioSource>();
                _uiSfxSource.playOnAwake = false;
                _uiSfxSource.loop = false;
                _uiSfxSource.spatialBlend = 0f;
                _uiSfxSource.ignoreListenerPause = true;
            }
            if (_ambientClip == null)
            {
                _ambientClip = CreateHotelRoomToneClip();
            }
            if (_hoverClip == null)
            {
                _hoverClip = CreateToneClip("UiHover", 520f, 0.035f, 18f);
            }
            if (_clickClip == null)
            {
                _clickClip = CreateToneClip("UiClick", 340f, 0.065f, 22f);
            }
        }

        private static AudioClip CreateHotelRoomToneClip()
        {
            const int sampleRate = 22050;
            const float duration = 4.0f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float loopFade = 1f;
                float lowHum = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.14f +
                               Mathf.Sin(2f * Mathf.PI * 82.4f * t) * 0.08f +
                               Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.04f;
                float slowSwell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * (t / duration));
                data[i] = lowHum * slowSwell * loopFade;
            }
            var clip = AudioClip.Create("HotelLobbyRoomTone", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(string name, float frequency, float duration, float decay)
        {
            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-decay * t);
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * env * 0.22f;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
