using System;
using System.Collections;
using Hotel1.Audio;
using Hotel1.Elevator;
using Hotel1.Lighting;
using Hotel1.Notebook;
using Hotel1.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hotel1.Flow
{
    public enum GameFlowState
    {
        MainMenu = 0,
        Intro = 1,
        Playing = 2,
        Paused = 3
    }

    public enum GameFlowSubPanel
    {
        None = 0,
        Settings = 1,
        Controls = 2,
        Confirm = 3,
        Credits = 4
    }

    /// <summary>
    /// Orchestrates the complete PHASE C game flow:
    /// Main Menu (3D lobby background) -> Cinematic Intro -> Gameplay (1F Lobby) -> Pause Menu -> Settings/Controls/Confirm -> Reload/Return.
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public sealed class GameFlowController : MonoBehaviour
    {
        private enum LaunchMode
        {
            MainMenu = 0,
            DirectGameplay = 1
        }

        private readonly struct IntroBeat
        {
            public readonly string Eyebrow;
            public readonly string Headline;
            public readonly string Body;
            public readonly float Duration;
            public readonly bool IsLetter;

            public IntroBeat(string eyebrow, string headline, string body, float duration, bool isLetter)
            {
                Eyebrow = eyebrow;
                Headline = headline;
                Body = body;
                Duration = duration;
                IsLetter = isLetter;
            }
        }

        private static readonly IntroBeat[] IntroBeats =
        {
            new IntroBeat(
                "2016년 11월 7일   ·   23:48",
                "해원호텔 304호",
                "탐사보도 기자 윤서진이 304호 침대 위에서 사망한 채 발견되었다.\n외부 침입의 흔적도, 살해에 쓰인 흉기도 남지 않았다.",
                6.0f,
                false),
            new IntroBeat(
                "미제 사건   ·   10년의 공백",
                "네 명의 용의자, 끝내 풀리지 않은 밤",
                "네 사람이 용의선상에 올랐지만 누구도 기소되지 않았다.\n세간의 의심은 야간 직원 박정호에게 쏠렸고, 해원호텔은 결국 문을 닫았다.",
                6.5f,
                false),
            new IntroBeat(
                "2026년 11월 7일   ·   사건 10주기",
                "박정호의 딸이 건넨 재조사 의뢰",
                "최근 세상을 떠난 박정호의 유품 속에서 오래된 열쇠와 미제출 진술서가 발견되었다.\n그녀는 장기 미제 사건 전문 사설탐정에게 과거 수사 자료와 함께 재조사를 의뢰했다.",
                7.0f,
                false),
            new IntroBeat(
                "E00   ·   박정호의 유품 속 진술서",
                "“나는 살인범이 아니다.”",
                "하지만 경찰에게 거짓말을 했고, 그 거짓말 때문에 진실은 영원히 묻혀버렸다.\n그날 밤, 네 사람이 서로 다른 이유로 자신의 죄를 숨겼다.\n다시 그 호텔에 들어가는 사람이 있다면, 부디 방 번호를 믿지 않았으면 한다.\n마지막 방에 모든 것이 남아 있다.",
                11.0f,
                true),
            new IntroBeat(
                "철거를 앞둔 폐쇄된 해원호텔",
                "1층 로비, 조사를 시작한다.",
                "정식 출입 허가를 받아 사건 10주기의 해원호텔에 들어섰다.\n10년 전 그날 밤의 기록이 아직 이 건물 어딘가에 남아 있다.",
                5.5f,
                false)
        };

        private static LaunchMode _nextLaunchMode = LaunchMode.MainMenu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _nextLaunchMode = LaunchMode.MainMenu;
        }

        public static GameFlowController Instance { get; private set; }
        public static bool HasActiveInstance => Instance != null;
        public static bool IsGameplayBlocked =>
            Instance != null &&
            (Instance._state != GameFlowState.Playing || Instance._releasedFrame == Time.frameCount);

        [Header("References")]
        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private CaseNotebookController notebookController;
        [SerializeField] private DocumentViewerController documentViewer;
        [SerializeField] private ClueInteractor clueInteractor;
        [SerializeField] private ElevatorManager elevatorManager;
        [SerializeField] private CaseFinaleController finaleController;

        private Canvas _flowCanvas;
        private GameFlowView _view;
        private GameSettingsManager _settings;
        private GameAudioRouter _audio;
        private Camera _menuCamera;

        private GameFlowState _state = GameFlowState.MainMenu;
        private GameFlowSubPanel _subPanel = GameFlowSubPanel.None;
        private int _releasedFrame = -1;
        private double _gameplayStartedAt;
        private bool _skipIntroRequested;
        private bool _isTransitioning;
        private float _introElapsedSinceStart;
        private Coroutine _introCoroutine;
        private Coroutine _hudCoroutine;

        // Cinematic menu camera base pose (1F Lobby framing Front Desk, Bell, Ledger, and Key Cabinet cleanly on right half)
        private readonly Vector3 _menuCamBasePos = new Vector3(-0.40f, 1.52f, -5.60f);
        private readonly Vector3 _menuCamLookTarget = new Vector3(-4.60f, 1.16f, -1.90f);

        public GameFlowState State => _state;
        public GameFlowSubPanel SubPanel => _subPanel;
        public GameSettingsManager Settings => _settings;
        public double GameplayStartedAt => _gameplayStartedAt;

        public void ConfigureReferences(
            TMP_FontAsset font,
            FirstPersonController player,
            Camera cam,
            CaseNotebookController notebook,
            DocumentViewerController doc,
            ClueInteractor interactor,
            ElevatorManager elevator,
            CaseFinaleController finale)
        {
            fontAsset = font;
            playerController = player;
            playerCamera = cam;
            notebookController = notebook;
            documentViewer = doc;
            clueInteractor = interactor;
            elevatorManager = elevator;
            finaleController = finale;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;

            ResolveSceneReferences();
            EnsureSubsystems();
            EnsureFlowCanvas();
            EnsureMenuCamera();

            _view = new GameFlowView(_flowCanvas, fontAsset);
        }

        private void Start()
        {
            _settings.ApplyAll(saveToPrefs: false);

            LaunchMode mode = _nextLaunchMode;
            _nextLaunchMode = LaunchMode.MainMenu;

            if (mode == LaunchMode.DirectGameplay)
            {
                EnterPlayingImmediate(showStartHud: true);
            }
            else
            {
                EnterMainMenuImmediate();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        private void Update()
        {
            if (_state == GameFlowState.MainMenu && _menuCamera != null && _menuCamera.enabled)
            {
                UpdateMenuCameraDrift();
            }

            Keyboard kb = Keyboard.current;
            if (kb == null || _isTransitioning) return;

            if (_state == GameFlowState.MainMenu)
            {
                if (kb.escapeKey.wasPressedThisFrame && _subPanel != GameFlowSubPanel.None)
                {
                    CloseSubPanel();
                }
                return;
            }

            if (_state == GameFlowState.Intro)
            {
                _introElapsedSinceStart += Time.unscaledDeltaTime;
                if (_introElapsedSinceStart > 0.25f &&
                    (kb.spaceKey.wasPressedThisFrame ||
                     kb.enterKey.wasPressedThisFrame ||
                     kb.numpadEnterKey.wasPressedThisFrame ||
                     kb.escapeKey.wasPressedThisFrame))
                {
                    SkipIntro();
                }
                return;
            }

            if (_state == GameFlowState.Paused)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (_subPanel != GameFlowSubPanel.None)
                    {
                        CloseSubPanel();
                    }
                    else
                    {
                        ResumeGame();
                    }
                }
                return;
            }

            if (_state == GameFlowState.Playing && _subPanel == GameFlowSubPanel.Credits && kb.escapeKey.wasPressedThisFrame)
            {
                CloseSubPanel();
            }

            if (_hudCoroutine != null &&
                ((notebookController != null && notebookController.IsOpen) ||
                 (documentViewer != null && documentViewer.IsOpen) ||
                 (finaleController != null && finaleController.IsOpen)))
            {
                StopCoroutine(_hudCoroutine);
                _hudCoroutine = null;
                _view.HideStartHud();
            }
        }

        private void LateUpdate()
        {
            if (_state != GameFlowState.Playing || _isTransitioning) return;

            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            // Respect Esc priority: if any lower UI is open or closed on this same frame, do NOT open Pause Menu.
            if (Time.frameCount == _releasedFrame) return;
            if (finaleController != null && finaleController.BlocksInput) return;
            if (documentViewer != null && (documentViewer.IsOpen || documentViewer.ClosedThisFrame)) return;
            if (notebookController != null && (notebookController.IsOpen || notebookController.ClosedThisFrame)) return;
            if (elevatorManager != null && elevatorManager.IsTransitioning) return;

            PauseGame();
        }

        public void StartNewGame()
        {
            if (_isTransitioning || _state != GameFlowState.MainMenu) return;
            StartCoroutine(TransitionToIntro());
        }

        public void SkipIntro()
        {
            if (_state != GameFlowState.Intro) return;
            _skipIntroRequested = true;
        }

        public void OpenSettings()
        {
            if (_state != GameFlowState.MainMenu && _state != GameFlowState.Paused) return;
            _subPanel = GameFlowSubPanel.Settings;
            _view.ShowSettings(_settings, CloseSubPanel);
        }

        public void OpenControls()
        {
            if (_state != GameFlowState.MainMenu && _state != GameFlowState.Paused) return;
            _subPanel = GameFlowSubPanel.Controls;
            _view.ShowControls(CloseSubPanel);
        }

        public void OpenCredits()
        {
            if (_state != GameFlowState.MainMenu && _state != GameFlowState.Paused &&
                !(finaleController != null && finaleController.IsSubmitted))
            {
                return;
            }
            _subPanel = GameFlowSubPanel.Credits;
            _view.ShowCredits(CloseSubPanel);
        }

        public void CloseSubPanel()
        {
            if (_subPanel == GameFlowSubPanel.None) return;
            _subPanel = GameFlowSubPanel.None;
            _releasedFrame = Time.frameCount;
            _view.ClearModal();
        }

        public void PauseGame()
        {
            if (_state != GameFlowState.Playing || _isTransitioning) return;
            if (finaleController != null && finaleController.IsOpen) return;

            _state = GameFlowState.Paused;
            _subPanel = GameFlowSubPanel.None;
            Time.timeScale = 0f;

            if (playerController != null)
            {
                playerController.SetNotebookOpen(true);
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            int found = 0;
            int total = 20;
            if (finaleController != null)
            {
                var req = finaleController.EvidenceCount(EvidenceKind.Required);
                var opt = finaleController.EvidenceCount(EvidenceKind.Optional);
                found = req.Found + opt.Found;
                total = req.Total + opt.Total;
            }
            TimeSpan elapsed = TimeSpan.FromSeconds(Math.Max(0, Time.realtimeSinceStartupAsDouble - _gameplayStartedAt));

            _view.ShowPauseMenu(
                found,
                total,
                elapsed,
                ResumeGame,
                OpenSettings,
                OpenControls,
                PromptRestartConfirm,
                PromptMainMenuConfirm,
                PromptQuitConfirm);
        }

        public void ResumeGame()
        {
            if (_state != GameFlowState.Paused) return;

            _subPanel = GameFlowSubPanel.None;
            _view.ClearScreen();
            _state = GameFlowState.Playing;
            _releasedFrame = Time.frameCount;
            Time.timeScale = 1f;

            if (playerController != null)
            {
                playerController.enabled = true;
                var cc = playerController.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = true;
                playerController.SetNotebookOpen(false);
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void PromptRestartConfirm()
        {
            if (_state != GameFlowState.Paused) return;
            _subPanel = GameFlowSubPanel.Confirm;
            _view.ShowConfirm(
                "처음부터 다시 시작할까요?",
                "현재 진행 중인 조사 기록과 금고 상태가 초기화되며 1층 로비에서 다시 시작합니다.\n(그래픽·사운드·조작 설정은 유지됩니다.)",
                "다시 시작",
                CloseSubPanel,
                RestartFromBeginning);
        }

        public void PromptMainMenuConfirm()
        {
            if (_state != GameFlowState.Paused) return;
            _subPanel = GameFlowSubPanel.Confirm;
            _view.ShowConfirm(
                "메인 메뉴로 돌아갈까요?",
                "현재 진행 중인 조사 데이터는 저장되지 않고 초기화됩니다.\n(사용자 설정은 유지됩니다.)",
                "메인 메뉴로",
                CloseSubPanel,
                ReturnToMainMenu);
        }

        public void PromptQuitConfirm()
        {
            if (_state != GameFlowState.Paused) return;
            _subPanel = GameFlowSubPanel.Confirm;
            _view.ShowConfirm(
                "게임을 종료할까요?",
                "현재 진행 중인 조사 내용은 저장되지 않습니다.\n정말 게임을 종료하시겠습니까?",
                "게임 종료",
                CloseSubPanel,
                QuitGame);
        }

        public void RestartFromBeginning()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;
            _nextLaunchMode = LaunchMode.DirectGameplay;
            GameHudOverlay.Instance?.ClearToastsImmediate();
            HorrorEventManager.Instance?.ResetAllEvents();
            HotelLightingController.Instance?.ResetAllLights();
            _audio?.ResetForRestartOrMenu(toMenu: false);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
        }

        public void ReturnToMainMenu()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;
            _nextLaunchMode = LaunchMode.MainMenu;
            GameHudOverlay.Instance?.ClearToastsImmediate();
            HorrorEventManager.Instance?.ResetAllEvents();
            HotelLightingController.Instance?.ResetAllLights();
            _audio?.ResetForRestartOrMenu(toMenu: true);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            Application.Quit();
        }

        /// <summary>
        /// Editor/test helper to inspect a specific intro beat cleanly for visual capture without waiting 36 seconds.
        /// </summary>
        public void DebugShowIntroBeat(int beatIndex)
        {
            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }
            _isTransitioning = false;
            _state = GameFlowState.Intro;
            _subPanel = GameFlowSubPanel.None;
            if (_menuCamera != null) _menuCamera.enabled = false;
            if (playerCamera != null) playerCamera.enabled = true;
            if (playerController != null) playerController.SetNotebookOpen(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            int idx = Mathf.Clamp(beatIndex, 0, IntroBeats.Length - 1);
            IntroBeat beat = IntroBeats[idx];
            _view.ShowIntro(SkipIntro);
            _view.SetFade(0f);
            _view.UpdateIntroBeat(beat.Eyebrow, beat.Headline, beat.Body, beat.IsLetter, 1f, (idx + 0.65f) / IntroBeats.Length);
        }

        /// <summary>
        /// Editor/test helper to jump directly into active gameplay state for verification.
        /// </summary>
        public void DebugEnterPlayingImmediate()
        {
            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }
            _isTransitioning = false;
            EnterPlayingImmediate(showStartHud: true);
        }

        private void EnterMainMenuImmediate()
        {
            _state = GameFlowState.MainMenu;
            _subPanel = GameFlowSubPanel.None;
            Time.timeScale = 1f;

            if (playerController != null)
            {
                playerController.SetNotebookOpen(true);
            }
            if (playerCamera != null)
            {
                playerCamera.enabled = false;
            }
            if (_menuCamera != null)
            {
                _menuCamera.enabled = true;
                UpdateMenuCameraDrift();
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _audio.SetMenuAmbienceActive(true);
            _view.ShowMainMenu(StartNewGame, OpenSettings, OpenControls, OpenCredits, QuitGame);
            _view.SetFade(0f);
        }

        private IEnumerator TransitionToIntro()
        {
            _isTransitioning = true;
            _subPanel = GameFlowSubPanel.None;
            _view.ClearModal();

            yield return FadeRoutine(0f, 1f, 0.45f);

            _state = GameFlowState.Intro;
            _skipIntroRequested = false;
            _introElapsedSinceStart = 0f;
            _audio?.SetBgmTrack(HotelBgmTrack.Intro, 1.0f);

            if (_menuCamera != null) _menuCamera.enabled = false;
            if (playerCamera != null) playerCamera.enabled = true;

            _view.ShowIntro(SkipIntro);
            _isTransitioning = false;

            yield return FadeRoutine(1f, 0f, 0.45f);

            _introCoroutine = StartCoroutine(PlayIntroSequence());
        }

        private IEnumerator PlayIntroSequence()
        {
            float totalDuration = 0f;
            foreach (IntroBeat b in IntroBeats) totalDuration += b.Duration;

            float elapsedTotal = 0f;
            for (int i = 0; i < IntroBeats.Length && !_skipIntroRequested; i++)
            {
                IntroBeat beat = IntroBeats[i];
                float beatTime = 0f;
                const float fadeIn = 0.75f;
                const float fadeOut = 0.65f;

                while (beatTime < beat.Duration && !_skipIntroRequested)
                {
                    beatTime += Time.unscaledDeltaTime;
                    float overall = Mathf.Clamp01((elapsedTotal + beatTime) / totalDuration);

                    float alpha;
                    if (beatTime < fadeIn)
                    {
                        alpha = Mathf.SmoothStep(0f, 1f, beatTime / fadeIn);
                    }
                    else if (beatTime > beat.Duration - fadeOut)
                    {
                        alpha = Mathf.SmoothStep(1f, 0f, (beatTime - (beat.Duration - fadeOut)) / fadeOut);
                    }
                    else
                    {
                        alpha = 1f;
                    }

                    _view.UpdateIntroBeat(beat.Eyebrow, beat.Headline, beat.Body, beat.IsLetter, alpha, overall);
                    yield return null;
                }

                elapsedTotal += beat.Duration;
            }

            _isTransitioning = true;
            yield return FadeRoutine(0f, 1f, 0.45f);
            EnterPlayingImmediate(showStartHud: true);
            yield return FadeRoutine(1f, 0f, 0.65f);
            _isTransitioning = false;
            _introCoroutine = null;

            if (_state == GameFlowState.Playing &&
                (notebookController == null || !notebookController.IsOpen) &&
                (documentViewer == null || !documentViewer.IsOpen) &&
                (finaleController == null || !finaleController.IsOpen))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void HideStartHudImmediate()
        {
            if (_hudCoroutine != null)
            {
                StopCoroutine(_hudCoroutine);
                _hudCoroutine = null;
            }
            _view?.HideStartHud();
        }

        private void EnterPlayingImmediate(bool showStartHud)
        {
            _state = GameFlowState.Playing;
            _subPanel = GameFlowSubPanel.None;
            _releasedFrame = Time.frameCount;
            Time.timeScale = 1f;

            _view.ClearScreen();
            _view.SetFade(0f);

            if (_menuCamera != null) _menuCamera.enabled = false;
            if (playerCamera != null) playerCamera.enabled = true;
            if (playerController != null)
            {
                playerController.enabled = true;
                var cc = playerController.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = true;
                playerController.SetNotebookOpen(false);
                playerController.SetMovementEnabled(true);
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            _gameplayStartedAt = Time.realtimeSinceStartupAsDouble;
            if (finaleController != null)
            {
                finaleController.MarkGameplayStart();
            }

            _audio.SetMenuAmbienceActive(false);
            _audio.SetAmbienceZone(HotelAmbienceZone.Lobby, 0.8f);

            if (showStartHud)
            {
                if (_hudCoroutine != null) StopCoroutine(_hudCoroutine);
                _hudCoroutine = StartCoroutine(ShowStartHudRoutine());
            }
        }

        private IEnumerator ShowStartHudRoutine()
        {
            _view.ShowStartHud();
            _view.SetStartHudAlpha(0f);

            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                _view.SetStartHudAlpha(t / 0.5f);
                yield return null;
            }
            _view.SetStartHudAlpha(1f);

            float hold = 0f;
            while (hold < 9.5f)
            {
                if (_state == GameFlowState.Playing)
                {
                    hold += Time.deltaTime;
                }
                yield return null;
            }

            float fadeOut = 0f;
            while (fadeOut < 1.2f)
            {
                fadeOut += Time.deltaTime;
                _view.SetStartHudAlpha(1f - fadeOut / 1.2f);
                yield return null;
            }

            _view.HideStartHud();
            _hudCoroutine = null;
        }

        private IEnumerator FadeRoutine(float from, float to, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                _view.SetFade(Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
                yield return null;
            }
            _view.SetFade(to);
        }

        private void UpdateMenuCameraDrift()
        {
            float t = Time.unscaledTime;
            Vector3 offset = new Vector3(
                Mathf.Sin(t * 0.22f) * 0.14f,
                Mathf.Sin(t * 0.35f) * 0.04f,
                Mathf.Cos(t * 0.18f) * 0.08f);
            _menuCamera.transform.position = _menuCamBasePos + offset;
            _menuCamera.transform.LookAt(_menuCamLookTarget);
        }

        private void ResolveSceneReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerCamera == null && playerController != null) playerCamera = playerController.GetComponentInChildren<Camera>();
            if (playerCamera == null) playerCamera = Camera.main;
            if (notebookController == null) notebookController = FindFirstObjectByType<CaseNotebookController>();
            if (documentViewer == null) documentViewer = FindFirstObjectByType<DocumentViewerController>();
            if (clueInteractor == null) clueInteractor = FindFirstObjectByType<ClueInteractor>();
            if (elevatorManager == null) elevatorManager = FindFirstObjectByType<ElevatorManager>();
            if (finaleController == null) finaleController = FindFirstObjectByType<CaseFinaleController>();
        }

        private void EnsureSubsystems()
        {
            _audio = GetComponent<GameAudioRouter>();
            if (_audio == null) _audio = gameObject.AddComponent<GameAudioRouter>();

            _settings = GetComponent<GameSettingsManager>();
            if (_settings == null) _settings = gameObject.AddComponent<GameSettingsManager>();
        }

        private void EnsureFlowCanvas()
        {
            GameObject existing = GameObject.Find("GameFlowCanvas");
            if (existing != null)
            {
                _flowCanvas = existing.GetComponent<Canvas>();
                return;
            }

            var go = new GameObject("GameFlowCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _flowCanvas = go.GetComponent<Canvas>();
            _flowCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _flowCanvas.sortingOrder = 100;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void EnsureMenuCamera()
        {
            Transform existing = transform.Find("MainMenuCamera");
            GameObject camGo = existing != null ? existing.gameObject : new GameObject("MainMenuCamera");
            camGo.transform.SetParent(transform, false);

            _menuCamera = camGo.GetComponent<Camera>();
            if (_menuCamera == null) _menuCamera = camGo.AddComponent<Camera>();
            _menuCamera.fieldOfView = 44f;
            _menuCamera.nearClipPlane = 0.1f;
            _menuCamera.farClipPlane = 38f;
            _menuCamera.clearFlags = CameraClearFlags.SolidColor;
            _menuCamera.backgroundColor = new Color(0.03f, 0.03f, 0.04f, 1f);
            _menuCamera.depth = 1f;

            var urpData = _menuCamera.GetUniversalAdditionalCameraData();
            if (urpData != null)
            {
                urpData.renderPostProcessing = true;
            }
        }
    }
}
