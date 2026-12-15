using System;
using System.Collections;
using System.Collections.Generic;
using Hotel1.Audio;
using Hotel1.Elevator;
using Hotel1.Notebook;
using Hotel1.Player;
using UnityEngine;

namespace Hotel1.Flow
{
    /// <summary>
    /// Central audio router for BGM, per-floor/zone Ambience crossfading, 2D UI/Interaction SFX,
    /// pooled 3D positional SFX/Horror audio, pause/resume handling, and restart cleanup.
    /// Master volume is applied strictly once via AudioListener.volume (never double-multiplied).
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

        [SerializeField] private HotelAudioLibrary library;

        public HotelAudioLibrary Library => library;
        public HotelBgmTrack CurrentBgmTrack => _currentBgm;
        public HotelAmbienceZone CurrentAmbienceZone => _currentZone;

        private AudioSource _bgmA;
        private AudioSource _bgmB;
        private bool _bgmUseA = true;
        private HotelBgmTrack _currentBgm = HotelBgmTrack.None;
        private Coroutine _bgmFadeCo;
        private float _bgmBaseLevel = 0.34f;

        private AudioSource _ambA;
        private AudioSource _ambB;
        private bool _ambUseA = true;
        private HotelAmbienceZone _currentZone = HotelAmbienceZone.None;
        private Coroutine _ambFadeCo;
        private float _ambBaseLevel = 0.36f;

        private AudioSource _uiSfxSource;
        private AudioSource _elevMoveSource;
        private readonly List<AudioSource> _spatialPool = new List<AudioSource>();
        private const int SpatialPoolSize = 8;
        private int _spatialCursor;

        private readonly Dictionary<string, float> _cooldowns = new Dictionary<string, float>();
        private float _duckMultiplier = 1f;
        private Coroutine _duckCo;
        private bool _isPaused;

        private FirstPersonController _player;
        private ElevatorManager _elevator;
        private DocumentViewerController _docViewer;
        private CaseFinaleController _finale;
        private float _zoneCheckTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureSingleAudioListener();
            EnsureSources();
            ApplyVolumesInternal();
        }

        private void Start()
        {
            ResolveSceneRefs();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            var flow = GameFlowController.Instance;
            if (flow == null) return;

            bool shouldPauseWorld = flow.State == GameFlowState.Paused;
            if (shouldPauseWorld != _isPaused)
            {
                SetGameplayPaused(shouldPauseWorld);
            }

            if (flow.State != GameFlowState.Playing) return;

            _zoneCheckTimer += Time.unscaledDeltaTime;
            if (_zoneCheckTimer >= 0.25f)
            {
                _zoneCheckTimer = 0f;
                UpdateDynamicAmbienceAndBgm();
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
            if (active)
            {
                SetBgmTrack(HotelBgmTrack.MainMenu, 0.8f);
                SetAmbienceZone(HotelAmbienceZone.Lobby, 0.8f);
            }
            else
            {
                var flow = GameFlowController.Instance;
                if (flow != null && flow.State == GameFlowState.Intro)
                {
                    SetBgmTrack(HotelBgmTrack.Intro, 1.0f);
                    SetAmbienceZone(HotelAmbienceZone.Lobby, 1.0f);
                }
                else
                {
                    SetBgmTrack(HotelBgmTrack.Exploration, 1.2f);
                }
            }
        }

        public void SetBgmTrack(HotelBgmTrack track, float fadeSeconds = 1.2f)
        {
            EnsureSources();
            if (track == _currentBgm) return;
            _currentBgm = track;

            _bgmBaseLevel = track switch
            {
                HotelBgmTrack.MainMenu => 0.36f,
                HotelBgmTrack.Intro => 0.32f,
                HotelBgmTrack.Exploration => 0.16f,
                HotelBgmTrack.Tension => 0.24f,
                HotelBgmTrack.Report => 0.24f,
                HotelBgmTrack.EndingTrue => 0.34f,
                HotelBgmTrack.EndingNormal => 0.32f,
                HotelBgmTrack.EndingBad => 0.36f,
                _ => 0f
            };

            AudioClip clip = library != null ? library.GetBgmClip(track) : null;
            AudioSource incoming = _bgmUseA ? _bgmB : _bgmA;
            AudioSource outgoing = _bgmUseA ? _bgmA : _bgmB;
            _bgmUseA = !_bgmUseA;

            if (_bgmFadeCo != null) StopCoroutine(_bgmFadeCo);
            _bgmFadeCo = StartCoroutine(CrossfadeRoutine(incoming, outgoing, clip, _bgmBaseLevel, fadeSeconds, isBgm: true));
        }

        public void SetAmbienceZone(HotelAmbienceZone zone, float fadeSeconds = 1.1f)
        {
            EnsureSources();
            if (zone == _currentZone) return;
            _currentZone = zone;

            _ambBaseLevel = zone switch
            {
                HotelAmbienceZone.Lobby => 0.34f,
                HotelAmbienceZone.Laundry => 0.40f,
                HotelAmbienceZone.Floor2 => 0.26f,
                HotelAmbienceZone.Floor3 => 0.34f,
                HotelAmbienceZone.Floor4 => 0.30f,
                HotelAmbienceZone.Room404 => 0.38f,
                HotelAmbienceZone.Elevator => 0.34f,
                _ => 0f
            };

            AudioClip clip = library != null ? library.GetAmbienceClip(zone) : null;
            AudioSource incoming = _ambUseA ? _ambB : _ambA;
            AudioSource outgoing = _ambUseA ? _ambA : _ambB;
            _ambUseA = !_ambUseA;

            if (_ambFadeCo != null) StopCoroutine(_ambFadeCo);
            _ambFadeCo = StartCoroutine(CrossfadeRoutine(incoming, outgoing, clip, _ambBaseLevel, fadeSeconds, isBgm: false));
        }

        public void TriggerHorrorDuck(float duckFactor = 0.32f, float holdSeconds = 2.4f)
        {
            if (_duckCo != null) StopCoroutine(_duckCo);
            _duckCo = StartCoroutine(DuckRoutine(Mathf.Clamp(duckFactor, 0.1f, 1f), holdSeconds));
        }

        public void SetGameplayPaused(bool paused)
        {
            _isPaused = paused;
            if (_ambA != null) { if (paused) _ambA.Pause(); else _ambA.UnPause(); }
            if (_ambB != null) { if (paused) _ambB.Pause(); else _ambB.UnPause(); }
            if (_elevMoveSource != null) { if (paused) _elevMoveSource.Pause(); else _elevMoveSource.UnPause(); }
            foreach (var s in _spatialPool)
            {
                if (s == null) continue;
                if (paused) s.Pause(); else s.UnPause();
            }
        }

        public void ResetForRestartOrMenu(bool toMenu)
        {
            if (_duckCo != null) { StopCoroutine(_duckCo); _duckCo = null; }
            _duckMultiplier = 1f;
            SetGameplayPaused(false);
            SetElevatorMoveLoop(false, Vector3.zero);
            foreach (var s in _spatialPool)
            {
                if (s != null) { s.Stop(); s.clip = null; }
            }
            _cooldowns.Clear();
            _currentZone = HotelAmbienceZone.None;
            _currentBgm = HotelBgmTrack.None;

            if (toMenu)
            {
                SetMenuAmbienceActive(true);
            }
            else
            {
                SetBgmTrack(HotelBgmTrack.Exploration, 0.8f);
                SetAmbienceZone(HotelAmbienceZone.Lobby, 0.8f);
            }
        }

        // ==================== 2D UI & INTERACTION SFX ====================

        public static void PlayUiHover() => Instance?.Play2D(Instance.library?.sfxUiHover, 0.34f, "ui_hover", 0.04f);
        public static void PlayUiClick() => Instance?.Play2D(Instance.library?.sfxUiClick, 0.52f, "ui_click", 0.04f);
        public static void PlayUiCancel() => Instance?.Play2D(Instance.library?.sfxUiCancel, 0.48f, "ui_cancel", 0.05f);
        public static void PlayPaperRustle() => Instance?.Play2D(Instance.library?.sfxPaperRustle, 0.58f, "paper", 0.10f);
        public static void PlayNotebookOpen() => Instance?.Play2D(Instance.library?.sfxNotebookOpen, 0.62f, "nb_open", 0.10f);
        public static void PlayNotebookClose() => Instance?.Play2D(Instance.library?.sfxNotebookClose, 0.56f, "nb_close", 0.10f);
        public static void PlayPageFlip() => Instance?.Play2D(Instance.library?.sfxPageFlip, 0.52f, "page_flip", 0.06f);
        public static void PlayClueAcquired() => Instance?.Play2D(Instance.library?.sfxClueAcquired, 0.58f, "clue_acq", 0.25f);
        public static void PlayDeductionMatch() => Instance?.Play2D(Instance.library?.sfxDeductionMatch, 0.65f, "deduction", 0.25f);
        public static void PlayReportSubmit() => Instance?.Play2D(Instance.library?.sfxReportSubmit, 0.72f, "report_sub", 0.20f);
        public static void PlaySafeKey() => Instance?.Play2D(Instance.library?.sfxSafeKey, 0.50f, "safe_key", 0.03f);
        public static void PlaySafeDelete() => Instance?.Play2D(Instance.library?.sfxSafeDelete, 0.48f, "safe_del", 0.04f);
        public static void PlaySafeError() => Instance?.Play2D(Instance.library?.sfxSafeError, 0.56f, "safe_err", 0.15f);
        public static void PlaySafeUnlock() => Instance?.Play2D(Instance.library?.sfxSafeUnlock, 0.74f, "safe_unl", 0.20f);
        public static void PlaySafeDoorOpen(Vector3 pos) => Instance?.Play3D(Instance.library?.sfxSafeDoorOpen, pos, 0.80f, 1.5f, 14f);
        public static void PlayServiceBellAt(Vector3 pos, float vol = 0.82f) => Instance?.Play3D(Instance.library?.sfxServiceBell, pos, vol, 1.5f, 18f);
        public static void PlayFrontPhoneClick(Vector3 pos) => Instance?.Play3D(Instance.library?.sfxFrontPhoneClick, pos, 0.64f, 1.2f, 10f);
        public static void PlayDoorHandle(Vector3 pos) => Instance?.Play3D(Instance.library?.sfxDoorHandle, pos, 0.60f, 1.2f, 12f);
        public static void PlayElevatorButton(Vector3 pos) => Instance?.Play3D(Instance.library?.sfxElevButton, pos, 0.58f, 1.0f, 10f);
        public static void PlayElevatorDoorClose(Vector3 pos) => Instance?.Play3D(Instance.library?.sfxElevDoorClose, pos, 0.72f, 1.5f, 16f);
        public static void PlayElevatorDoorOpen(Vector3 pos) => Instance?.Play3D(Instance.library?.sfxElevDoorOpen, pos, 0.72f, 1.5f, 16f);
        public static void PlayElevatorArrive(Vector3 pos) => Instance?.Play3D(Instance.library?.sfxElevArriveBell, pos, 0.76f, 1.5f, 18f);

        public static void SetElevatorMoveLoop(bool active, Vector3 pos)
        {
            if (Instance == null) return;
            Instance.EnsureSources();
            if (Instance._elevMoveSource == null) return;

            Instance._elevMoveSource.transform.position = pos;
            if (active && Instance.library != null && Instance.library.sfxElevMoveLoop != null)
            {
                Instance._elevMoveSource.clip = Instance.library.sfxElevMoveLoop;
                Instance._elevMoveSource.volume = _sfxVolume * 0.48f;
                if (!Instance._elevMoveSource.isPlaying) Instance._elevMoveSource.Play();
            }
            else
            {
                Instance._elevMoveSource.Stop();
            }
        }

        public static void PlaySfx(AudioSource source, AudioClip clip, float volumeScale = 1f)
        {
            if (source == null || clip == null) return;
            source.PlayOneShot(clip, Mathf.Clamp01(volumeScale) * _sfxVolume);
        }

        public AudioSource Play2D(AudioClip clip, float volume = 0.6f, string cooldownKey = null, float cooldownSec = 0f)
        {
            if (clip == null) return null;
            EnsureSources();
            if (!CanPassCooldown(cooldownKey, cooldownSec)) return null;
            _uiSfxSource.PlayOneShot(clip, Mathf.Clamp01(volume) * _sfxVolume);
            return _uiSfxSource;
        }

        public AudioSource Play3D(AudioClip clip, Vector3 worldPos, float volume = 0.8f, float minDist = 1.5f, float maxDist = 18f, bool isHorror = false)
        {
            if (clip == null) return null;
            EnsureSources();
            AudioSource src = AcquireSpatialSource();
            if (src == null) return null;

            src.Stop();
            src.transform.position = worldPos;
            src.clip = clip;
            src.loop = false;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = Mathf.Max(0.5f, minDist);
            src.maxDistance = Mathf.Max(minDist + 2f, maxDist);
            src.pitch = 1f;
            src.volume = Mathf.Clamp01(volume) * _sfxVolume * (isHorror ? 1.0f : 0.92f);
            src.Play();
            return src;
        }

        public Coroutine PlayMoving3D(AudioClip clip, Vector3 fromPos, Vector3 toPos, float duration, float volume = 0.85f, float minDist = 1.5f, float maxDist = 20f)
        {
            if (clip == null) return null;
            return StartCoroutine(Moving3DRoutine(clip, fromPos, toPos, duration, volume, minDist, maxDist));
        }

        private IEnumerator Moving3DRoutine(AudioClip clip, Vector3 fromPos, Vector3 toPos, float duration, float volume, float minDist, float maxDist)
        {
            AudioSource src = Play3D(clip, fromPos, volume, minDist, maxDist, isHorror: true);
            if (src == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration && src != null && src.isPlaying)
            {
                if (Time.timeScale > 0f)
                {
                    elapsed += Time.deltaTime;
                    src.transform.position = Vector3.Lerp(fromPos, toPos, Mathf.Clamp01(elapsed / duration));
                }
                yield return null;
            }
        }

        // ==================== ZONE TRACKING ====================

        private void UpdateDynamicAmbienceAndBgm()
        {
            ResolveSceneRefs();
            if (_player == null) return;
            if (_finale != null && _finale.IsSubmitted) return; // Ending owns BGM

            Vector3 p = _player.transform.position;
            HotelAmbienceZone zone = ClassifyZone(p, _elevator != null && _elevator.IsPlayerInElevator);
            if (zone != _currentZone)
            {
                SetAmbienceZone(zone, 1.0f);
            }

            // Quiet ambience slightly while reading important evidence inside 404
            bool reading404 = zone == HotelAmbienceZone.Room404 && _docViewer != null && _docViewer.IsOpen;
            if (_ambA != null && _ambB != null)
            {
                float targetReadScale = reading404 ? 0.55f : 1.0f;
                ApplyVolumesInternal(targetReadScale);
            }

            // BGM switches naturally between Report, Tension (3F~4F/404), and Exploration (1F~2F)
            HotelBgmTrack desiredBgm = (_finale != null && _finale.IsOpen && !_finale.IsSubmitted && _finale.CanFileReport)
                ? HotelBgmTrack.Report
                : (zone == HotelAmbienceZone.Floor3 || zone == HotelAmbienceZone.Floor4 || zone == HotelAmbienceZone.Room404)
                    ? HotelBgmTrack.Tension
                    : HotelBgmTrack.Exploration;
            if (desiredBgm != _currentBgm)
            {
                SetBgmTrack(desiredBgm, 1.8f);
            }
        }

        public static HotelAmbienceZone ClassifyZone(Vector3 pos, bool inElevator)
        {
            if (inElevator) return HotelAmbienceZone.Elevator;
            if (pos.x < 50f)
            {
                if (pos.x > 1.75f && pos.z >= 10.5f && pos.z <= 21.5f) return HotelAmbienceZone.Laundry;
                return HotelAmbienceZone.Lobby;
            }
            if (pos.x < 150f) return HotelAmbienceZone.Floor2;
            if (pos.x < 250f) return HotelAmbienceZone.Floor3;
            // 4F: Room_404 is at x < 298.2, z < 8.8
            if (pos.x < 298.2f && pos.z < 8.8f) return HotelAmbienceZone.Room404;
            return HotelAmbienceZone.Floor4;
        }

        // ==================== INTERNALS ====================

        private bool CanPassCooldown(string key, float sec)
        {
            if (string.IsNullOrEmpty(key) || sec <= 0f) return true;
            float now = Time.unscaledTime;
            if (_cooldowns.TryGetValue(key, out float nextAllowed) && now < nextAllowed) return false;
            _cooldowns[key] = now + sec;
            return true;
        }

        private void ResolveSceneRefs()
        {
            if (_player == null) _player = FindFirstObjectByType<FirstPersonController>();
            if (_elevator == null) _elevator = FindFirstObjectByType<ElevatorManager>();
            if (_docViewer == null) _docViewer = FindFirstObjectByType<DocumentViewerController>();
            if (_finale == null) _finale = FindFirstObjectByType<CaseFinaleController>();
        }

        private void ApplyVolumesInternal(float readingScale = 1f)
        {
            AudioListener.volume = _masterVolume;
            AudioSource activeBgm = _bgmUseA ? _bgmA : _bgmB;
            AudioSource activeAmb = _ambUseA ? _ambA : _ambB;
            if (_bgmFadeCo == null && activeBgm != null && activeBgm.isPlaying)
                activeBgm.volume = _bgmVolume * _bgmBaseLevel * _duckMultiplier;
            if (_ambFadeCo == null && activeAmb != null && activeAmb.isPlaying)
                activeAmb.volume = _bgmVolume * _ambBaseLevel * _duckMultiplier * readingScale;
            if (_elevMoveSource != null && _elevMoveSource.isPlaying)
                _elevMoveSource.volume = _sfxVolume * 0.48f;
        }

        private IEnumerator CrossfadeRoutine(AudioSource incoming, AudioSource outgoing, AudioClip clip, float baseLevel, float dur, bool isBgm)
        {
            float startOut = outgoing != null ? outgoing.volume : 0f;
            if (incoming != null && clip != null)
            {
                incoming.clip = clip;
                incoming.loop = true;
                incoming.volume = 0f;
                incoming.Play();
            }

            float elapsed = 0f;
            dur = Mathf.Max(0.05f, dur);
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float targetIn = _bgmVolume * baseLevel * _duckMultiplier;
                if (incoming != null && clip != null) incoming.volume = Mathf.Lerp(0f, targetIn, t);
                if (outgoing != null && outgoing.isPlaying) outgoing.volume = Mathf.Lerp(startOut, 0f, t);
                yield return null;
            }

            if (outgoing != null) { outgoing.Stop(); outgoing.volume = 0f; }
            if (incoming != null && clip != null) incoming.volume = _bgmVolume * baseLevel * _duckMultiplier;
            if (isBgm) _bgmFadeCo = null; else _ambFadeCo = null;
        }

        private IEnumerator DuckRoutine(float factor, float holdSec)
        {
            float elapsed = 0f;
            float start = _duckMultiplier;
            while (elapsed < 0.25f)
            {
                elapsed += Time.unscaledDeltaTime;
                _duckMultiplier = Mathf.Lerp(start, factor, elapsed / 0.25f);
                ApplyVolumesInternal();
                yield return null;
            }
            _duckMultiplier = factor;
            ApplyVolumesInternal();
            yield return new WaitForSecondsRealtime(holdSec);
            elapsed = 0f;
            while (elapsed < 0.85f)
            {
                elapsed += Time.unscaledDeltaTime;
                _duckMultiplier = Mathf.Lerp(factor, 1f, elapsed / 0.85f);
                ApplyVolumesInternal();
                yield return null;
            }
            _duckMultiplier = 1f;
            ApplyVolumesInternal();
            _duckCo = null;
        }

        private AudioSource AcquireSpatialSource()
        {
            for (int i = 0; i < _spatialPool.Count; i++)
            {
                int idx = (_spatialCursor + i) % _spatialPool.Count;
                if (_spatialPool[idx] != null && !_spatialPool[idx].isPlaying)
                {
                    _spatialCursor = (idx + 1) % _spatialPool.Count;
                    return _spatialPool[idx];
                }
            }
            if (_spatialPool.Count == 0) return null;
            AudioSource recycled = _spatialPool[_spatialCursor];
            _spatialCursor = (_spatialCursor + 1) % _spatialPool.Count;
            return recycled;
        }

        private void EnsureSingleAudioListener()
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            AudioListener keeper = null;
            foreach (var l in listeners)
            {
                if (l == null) continue;
                if (l.GetComponent<Camera>() == Camera.main) { keeper = l; break; }
            }
            if (keeper == null && listeners.Length > 0) keeper = listeners[0];
            foreach (var l in listeners)
            {
                if (l != null && l != keeper) l.enabled = false;
            }
        }

        private void EnsureSources()
        {
            if (_bgmA == null) _bgmA = Create2DSource("Audio_BGM_A", loop: true, ignorePause: true);
            if (_bgmB == null) _bgmB = Create2DSource("Audio_BGM_B", loop: true, ignorePause: true);
            if (_ambA == null) _ambA = Create2DSource("Audio_AMB_A", loop: true, ignorePause: false);
            if (_ambB == null) _ambB = Create2DSource("Audio_AMB_B", loop: true, ignorePause: false);
            if (_uiSfxSource == null) _uiSfxSource = Create2DSource("Audio_UI_SFX", loop: false, ignorePause: true);
            if (_elevMoveSource == null)
            {
                var go = new GameObject("Audio_ElevatorMove");
                go.transform.SetParent(transform, false);
                _elevMoveSource = go.AddComponent<AudioSource>();
                _elevMoveSource.playOnAwake = false;
                _elevMoveSource.loop = true;
                _elevMoveSource.spatialBlend = 0.65f;
                _elevMoveSource.minDistance = 2f;
                _elevMoveSource.maxDistance = 12f;
            }
            if (_spatialPool.Count == 0)
            {
                for (int i = 0; i < SpatialPoolSize; i++)
                {
                    var go = new GameObject($"Audio_Spatial3D_{i}");
                    go.transform.SetParent(transform, false);
                    var s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.loop = false;
                    s.spatialBlend = 1f;
                    s.rolloffMode = AudioRolloffMode.Logarithmic;
                    _spatialPool.Add(s);
                }
            }
        }

        private AudioSource Create2DSource(string childName, bool loop, bool ignorePause)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = ignorePause;
            return src;
        }

#if UNITY_EDITOR
        public void EditorSetLibrary(HotelAudioLibrary lib) => library = lib;
#endif
    }
}
