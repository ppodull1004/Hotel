using System;
using System.Collections.Generic;
using Hotel1.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hotel1.Flow
{
    [Serializable]
    public struct GameSettingsData
    {
        public int resolutionWidth;
        public int resolutionHeight;
        public bool fullscreen;
        public int qualityLevel;
        public float brightness;      // -1.5 .. +1.5 (URP postExposure / gamma)
        public bool vsync;
        public float masterVolume;    // 0 .. 1
        public float bgmVolume;       // 0 .. 1
        public float sfxVolume;       // 0 .. 1
        public float mouseSensitivity;// 0.05 .. 0.45
        public bool invertY;
        public bool reducedHorrorLighting;
    }

    /// <summary>
    /// Persists and applies Graphics, Audio, and Control settings across Main Menu, Gameplay, and restarts.
    /// </summary>
    public sealed class GameSettingsManager : MonoBehaviour
    {
        private const string KeyPrefix = "TLR_Settings_";
        private const string KeyResW = KeyPrefix + "ResW";
        private const string KeyResH = KeyPrefix + "ResH";
        private const string KeyFullscreen = KeyPrefix + "Fullscreen";
        private const string KeyQuality = KeyPrefix + "Quality";
        private const string KeyBrightness = KeyPrefix + "Brightness";
        private const string KeyVsync = KeyPrefix + "Vsync";
        private const string KeyMaster = KeyPrefix + "MasterVol";
        private const string KeyBgm = KeyPrefix + "BgmVol";
        private const string KeySfx = KeyPrefix + "SfxVol";
        private const string KeySens = KeyPrefix + "MouseSens";
        private const string KeyInvertY = KeyPrefix + "InvertY";
        private const string KeyReducedHorrorLight = KeyPrefix + "ReducedHorrorLight";

        public static GameSettingsManager Instance { get; private set; }

        public GameSettingsData Current => _current;
        public IReadOnlyList<Vector2Int> AvailableResolutions => _resolutions;
        public event Action<GameSettingsData> SettingsApplied;

        private GameSettingsData _current;
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private Volume _brightnessVolume;
        private ColorAdjustments _colorAdjustments;
        private LiftGammaGain _liftGammaGain;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildResolutionList();
            EnsureBrightnessVolume();
            LoadFromPrefs();
            ApplyAll(saveToPrefs: false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public GameSettingsData GetDefaults()
        {
            int defaultQuality = Mathf.Clamp(QualitySettings.names.Length - 1, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            Vector2Int defaultRes = _resolutions.Count > 0
                ? _resolutions[_resolutions.Count - 1]
                : new Vector2Int(1920, 1080);

            foreach (Vector2Int r in _resolutions)
            {
                if (r.x == 1920 && r.y == 1080)
                {
                    defaultRes = r;
                    break;
                }
            }

            return new GameSettingsData
            {
                resolutionWidth = defaultRes.x,
                resolutionHeight = defaultRes.y,
                fullscreen = true,
                qualityLevel = defaultQuality,
                brightness = 0f,
                vsync = true,
                masterVolume = 0.85f,
                bgmVolume = 0.70f,
                sfxVolume = 0.85f,
                mouseSensitivity = 0.15f,
                invertY = false,
                reducedHorrorLighting = false
            };
        }

        public void LoadFromPrefs()
        {
            GameSettingsData def = GetDefaults();
            _current = new GameSettingsData
            {
                resolutionWidth = PlayerPrefs.GetInt(KeyResW, def.resolutionWidth),
                resolutionHeight = PlayerPrefs.GetInt(KeyResH, def.resolutionHeight),
                fullscreen = PlayerPrefs.GetInt(KeyFullscreen, def.fullscreen ? 1 : 0) != 0,
                qualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, def.qualityLevel), 0, Mathf.Max(0, QualitySettings.names.Length - 1)),
                brightness = Mathf.Clamp(PlayerPrefs.GetFloat(KeyBrightness, def.brightness), -1.5f, 1.5f),
                vsync = PlayerPrefs.GetInt(KeyVsync, def.vsync ? 1 : 0) != 0,
                masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMaster, def.masterVolume)),
                bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyBgm, def.bgmVolume)),
                sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfx, def.sfxVolume)),
                mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeySens, def.mouseSensitivity), 0.05f, 0.45f),
                invertY = PlayerPrefs.GetInt(KeyInvertY, def.invertY ? 1 : 0) != 0,
                reducedHorrorLighting = PlayerPrefs.GetInt(KeyReducedHorrorLight, def.reducedHorrorLighting ? 1 : 0) != 0
            };
        }

        public void SaveToPrefs()
        {
            PlayerPrefs.SetInt(KeyResW, _current.resolutionWidth);
            PlayerPrefs.SetInt(KeyResH, _current.resolutionHeight);
            PlayerPrefs.SetInt(KeyFullscreen, _current.fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(KeyQuality, _current.qualityLevel);
            PlayerPrefs.SetFloat(KeyBrightness, _current.brightness);
            PlayerPrefs.SetInt(KeyVsync, _current.vsync ? 1 : 0);
            PlayerPrefs.SetFloat(KeyMaster, _current.masterVolume);
            PlayerPrefs.SetFloat(KeyBgm, _current.bgmVolume);
            PlayerPrefs.SetFloat(KeySfx, _current.sfxVolume);
            PlayerPrefs.SetFloat(KeySens, _current.mouseSensitivity);
            PlayerPrefs.SetInt(KeyInvertY, _current.invertY ? 1 : 0);
            PlayerPrefs.SetInt(KeyReducedHorrorLight, _current.reducedHorrorLighting ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void ResetToDefaults()
        {
            _current = GetDefaults();
            ApplyAll(saveToPrefs: true);
        }

        public int GetCurrentResolutionIndex()
        {
            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].x == _current.resolutionWidth && _resolutions[i].y == _current.resolutionHeight)
                {
                    return i;
                }
            }
            return Mathf.Max(0, _resolutions.Count - 1);
        }

        public void SetResolutionByIndex(int index)
        {
            if (_resolutions.Count == 0) return;
            int clamped = Mathf.Clamp(index, 0, _resolutions.Count - 1);
            _current.resolutionWidth = _resolutions[clamped].x;
            _current.resolutionHeight = _resolutions[clamped].y;
            ApplyGraphics();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetFullscreen(bool fullscreen)
        {
            _current.fullscreen = fullscreen;
            ApplyGraphics();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetQualityLevel(int level)
        {
            _current.qualityLevel = Mathf.Clamp(level, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            ApplyGraphics();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetVSync(bool vsync)
        {
            _current.vsync = vsync;
            ApplyGraphics();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetBrightness(float brightness)
        {
            _current.brightness = Mathf.Clamp(brightness, -1.5f, 1.5f);
            ApplyBrightness();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetMasterVolume(float volume)
        {
            _current.masterVolume = Mathf.Clamp01(volume);
            ApplyAudio();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetBgmVolume(float volume)
        {
            _current.bgmVolume = Mathf.Clamp01(volume);
            ApplyAudio();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetSfxVolume(float volume)
        {
            _current.sfxVolume = Mathf.Clamp01(volume);
            ApplyAudio();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetMouseSensitivity(float sensitivity)
        {
            _current.mouseSensitivity = Mathf.Clamp(sensitivity, 0.05f, 0.45f);
            ApplyControls();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetInvertY(bool invertY)
        {
            _current.invertY = invertY;
            ApplyControls();
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void SetReducedHorrorLighting(bool reduced)
        {
            _current.reducedHorrorLighting = reduced;
            SaveToPrefs();
            SettingsApplied?.Invoke(_current);
        }

        public void ApplyAll(bool saveToPrefs)
        {
            ApplyGraphics();
            ApplyBrightness();
            ApplyAudio();
            ApplyControls();
            if (saveToPrefs)
            {
                SaveToPrefs();
            }
            SettingsApplied?.Invoke(_current);
        }

        private void ApplyGraphics()
        {
            if (QualitySettings.names.Length > 0 && QualitySettings.GetQualityLevel() != _current.qualityLevel)
            {
                QualitySettings.SetQualityLevel(_current.qualityLevel, true);
            }
            EnableCameraPostProcessing();

            QualitySettings.vSyncCount = _current.vsync ? 1 : 0;

            FullScreenMode mode = _current.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (!Application.isEditor)
            {
                Screen.SetResolution(_current.resolutionWidth, _current.resolutionHeight, mode);
            }
        }

        private void ApplyBrightness()
        {
            EnsureBrightnessVolume();
            if (_colorAdjustments != null)
            {
                _colorAdjustments.postExposure.Override(_current.brightness * 0.65f);
            }
            if (_liftGammaGain != null)
            {
                float g = _current.brightness * 0.30f;
                _liftGammaGain.gamma.Override(new Vector4(1f, 1f, 1f, g));
            }
            EnableCameraPostProcessing();
        }

        private void ApplyAudio()
        {
            GameAudioRouter.SetVolumes(_current.masterVolume, _current.bgmVolume, _current.sfxVolume);
        }

        private void ApplyControls()
        {
            FirstPersonController fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null)
            {
                fpc.SetLookSettings(_current.mouseSensitivity, _current.invertY);
            }
        }

        private void EnsureBrightnessVolume()
        {
            if (_brightnessVolume != null && _colorAdjustments != null) return;

            GameObject volGo = GameObject.Find("SettingsPostVolume");
            if (volGo == null)
            {
                volGo = new GameObject("SettingsPostVolume");
                volGo.transform.SetParent(transform, false);
            }

            _brightnessVolume = volGo.GetComponent<Volume>();
            if (_brightnessVolume == null)
            {
                _brightnessVolume = volGo.AddComponent<Volume>();
            }
            _brightnessVolume.isGlobal = true;
            _brightnessVolume.priority = 100f;

            VolumeProfile profile = _brightnessVolume.profile;
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "RuntimeSettingsVolumeProfile";
                _brightnessVolume.profile = profile;
            }

            if (!profile.TryGet(out _colorAdjustments))
            {
                _colorAdjustments = profile.Add<ColorAdjustments>(false);
            }
            _colorAdjustments.active = true;

            if (!profile.TryGet(out _liftGammaGain))
            {
                _liftGammaGain = profile.Add<LiftGammaGain>(false);
            }
            _liftGammaGain.active = true;
        }

        private static void EnableCameraPostProcessing()
        {
            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            bool highQuality = QualitySettings.names.Length <= 1 || QualitySettings.GetQualityLevel() >= maxQuality;
            foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cam == null) continue;
                cam.allowHDR = true;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null)
                {
                    data.renderPostProcessing = true;
                    data.antialiasing = highQuality
                        ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                        : AntialiasingMode.FastApproximateAntialiasing;
                    data.antialiasingQuality = highQuality ? AntialiasingQuality.High : AntialiasingQuality.Low;
                }
            }
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            var seen = new HashSet<string>();

            foreach (Resolution r in Screen.resolutions)
            {
                if (r.width < 1024 || r.height < 576) continue;
                string key = $"{r.width}x{r.height}";
                if (seen.Add(key))
                {
                    _resolutions.Add(new Vector2Int(r.width, r.height));
                }
            }

            Vector2Int[] standard =
            {
                new Vector2Int(1280, 720),
                new Vector2Int(1366, 768),
                new Vector2Int(1600, 900),
                new Vector2Int(1920, 1080)
            };
            foreach (Vector2Int s in standard)
            {
                string key = $"{s.x}x{s.y}";
                if (seen.Add(key))
                {
                    _resolutions.Add(s);
                }
            }

            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }
    }
}
