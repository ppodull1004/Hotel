using System.Collections;
using Hotel1.Elevator;
using Hotel1.Flow;
using Hotel1.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hotel1.Notebook
{
    [DefaultExecutionOrder(-25)]
    public sealed class CaseFinaleController : MonoBehaviour
    {
        private enum Panel { None, Pin, Contents, Report, Confirm, Ending, Results }
        private static readonly Key[] Digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private static readonly Key[] Pad = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        [SerializeField] private Canvas canvas;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private CaseNotebookController notebook;
        [SerializeField] private DocumentViewerController document;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private ElevatorManager elevator;
        [SerializeField] private CaseSafe safe;
        [SerializeField] private Transform checkoutView;
        [SerializeField] private Transform phoneView;
        [SerializeField] private Transform elevatorView;
        [SerializeField] private AudioClip checkoutCue;
        [SerializeField] private AudioClip phoneCue;
        [SerializeField] private AudioClip elevatorCue;

        private Panel _panel;
        private CaseFinaleView _ui;
        private readonly CaseReport _report = new CaseReport();
        private CaseReport.Score? _score;
        private int _question;
        private string _pin = "";
        private int _invalidAttempts;
        private bool _readingSafe;
        private bool _skipEnding;
        private bool _restarting;
        private int _releasedFrame = -1;
        private CursorLockMode _previousLock;
        private bool _previousVisibility;
        private double _startedAt;
        private double _finishedAt;

        public bool IsOpen => _panel != Panel.None;
        public bool BlocksInput => IsOpen || _releasedFrame == Time.frameCount;
        internal event System.Action<CaseEnding> EndingStarted;
        public bool CanFileReport
        {
            get
            {
                var required = EvidenceCount(EvidenceKind.Required);
                return _score == null && required.Total == 18 && required.Found == required.Total;
            }
        }
        public bool IsSubmitted => _score.HasValue;

        private void Awake()
        {
            _startedAt = Time.realtimeSinceStartupAsDouble;
            _ui = new CaseFinaleView(canvas, font);
        }

        public void MarkGameplayStart()
        {
            _startedAt = Time.realtimeSinceStartupAsDouble;
        }

        private void OnEnable() => document.Closed += ReturnToSafe;
        private void OnDisable() => document.Closed -= ReturnToSafe;

        public (int Found, int Total) EvidenceCount(EvidenceKind kind)
        {
            int total = 0;
            int found = 0;
            for (int i = 0; i < 20; i++)
            {
                string id = $"E{i:00}";
                CaseRecordData record = notebook.GetRecordById(id);
                if (record == null || record.evidenceKind != kind) continue;
                total++;
                if (notebook.IsRecordUnlocked(id)) found++;
            }
            return (found, total);
        }

        private void Update()
        {
            if (GameFlowController.IsGameplayBlocked) return;
            Keyboard keyboard = Keyboard.current;
            if (!IsOpen || keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (_panel == Panel.Confirm) ShowReport();
                else if (_panel != Panel.Ending && _panel != Panel.Results && !safe.IsOpening) Close();
                return;
            }

            bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            if (_panel == Panel.Pin)
            {
                if (safe.IsOpening) return;
                if (keyboard.backspaceKey.wasPressedThisFrame) DeleteDigit();
                if (keyboard.deleteKey.wasPressedThisFrame) ClearPin();
                for (int i = 0; i < Digits.Length; i++)
                    if (keyboard[Digits[i]].wasPressedThisFrame || keyboard[Pad[i]].wasPressedThisFrame) AddDigit(i);
                if (enter) ConfirmPin();
            }
            else if (_panel == Panel.Report)
            {
                if (keyboard.leftArrowKey.wasPressedThisFrame) MoveQuestion(-1);
                if (keyboard.rightArrowKey.wasPressedThisFrame) MoveQuestion(1);
            }
            else if (_panel == Panel.Ending && enter)
            {
                _skipEnding = true;
            }
        }

        public bool OpenSafe(ClueInspectable target)
        {
            if (target != safe.Clue || !CanEnter()) return false;
            if (safe.IsOpen) ShowContents();
            else
            {
                _pin = "";
                Enter(Panel.Pin);
                _ui.ShowPin(AddDigit, DeleteDigit, ClearPin, ConfirmPin, Close);
                _ui.UpdatePin(_pin, PinHint(), false);
            }
            return true;
        }

        public bool OpenReport()
        {
            if (!CanFileReport || !CanEnter(allowNotebook: true)) return false;
            if (notebook.IsOpen) notebook.CloseNotebook();
            ShowReport();
            return true;
        }

        private bool CanEnter(bool allowNotebook = false)
        {
            return !GameFlowController.IsGameplayBlocked && !IsOpen && !document.IsOpen && (allowNotebook || !notebook.IsOpen) &&
                   !elevator.IsTransitioning && _score == null;
        }

        private void Enter(Panel next)
        {
            if (!IsOpen)
            {
                _previousLock = Cursor.lockState;
                _previousVisibility = Cursor.visible;
                player.SetNotebookOpen(true);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            _panel = next;
        }

        private void Close()
        {
            if (!IsOpen || safe.IsOpening) return;
            _panel = Panel.None;
            _releasedFrame = Time.frameCount;
            _ui.Hide();
            player.SetNotebookOpen(false);
            Cursor.lockState = _previousLock;
            Cursor.visible = _previousVisibility;
        }

        private void AddDigit(int digit)
        {
            if (_panel != Panel.Pin || safe.IsOpening || _pin.Length == 4) return;
            _pin += digit.ToString();
            GameAudioRouter.PlaySafeKey();
            _ui.UpdatePin(_pin, PinHint(), false);
        }

        private void DeleteDigit()
        {
            if (_pin.Length == 0 || safe.IsOpening) return;
            _pin = _pin.Substring(0, _pin.Length - 1);
            GameAudioRouter.PlaySafeDelete();
            _ui.UpdatePin(_pin, PinHint(), false);
        }

        private void ClearPin()
        {
            if (safe.IsOpening) return;
            _pin = "";
            GameAudioRouter.PlaySafeDelete();
            _ui.UpdatePin(_pin, PinHint(), false);
        }

        private string PinHint()
        {
            return _invalidAttempts >= 2 && notebook.IsRecordUnlocked("E07")
                ? "박정호의 메모와 사건 기록에서 월과 일을 확인하세요."
                : "네 자리 숫자를 입력하세요.";
        }

        private void ConfirmPin()
        {
            if (_panel != Panel.Pin || safe.IsOpening || safe.IsOpen) return;
            if (_pin.Length != 4)
            {
                GameAudioRouter.PlaySafeError();
                _ui.UpdatePin(_pin, "네 자리를 모두 입력하세요.", true);
                return;
            }
            if (!safe.TryOpen(_pin))
            {
                _invalidAttempts++;
                _pin = "";
                GameAudioRouter.PlaySafeError();
                _ui.UpdatePin(_pin, $"비밀번호가 일치하지 않습니다.\n{PinHint()}", true);
                return;
            }
            _pin = "";
            GameAudioRouter.PlaySafeUnlock();
            GameAudioRouter.PlaySafeDoorOpen(safe.transform.position);
            _ui.PinAccepted();
            StartCoroutine(FinishSafeOpening());
        }

        private IEnumerator FinishSafeOpening()
        {
            yield return new WaitUntil(() => safe.IsOpen);
            notebook.TryAcquireSafeRecord(safe, notebook.GetRecordById("E16"));
            if (_panel == Panel.Pin) ShowContents();
        }

        private void ShowContents()
        {
            Enter(Panel.Contents);
            _ui.ShowContents(safe.Clue.SafeContents, notebook.IsRecordUnlocked, ReadSafeRecord, Close);
        }

        private void ReadSafeRecord(CaseRecordData record)
        {
            if (_panel != Panel.Contents || !safe.ContainsRevealedRecord(record)) return;
            bool acquired = notebook.TryAcquireSafeRecord(safe, record);
            Close();
            _readingSafe = document.OpenDocument(title: record.title, body: record.body,
                source: record.sourceOrLocation, newlyRecorded: acquired, replacingFinale: true);
        }

        private void ReturnToSafe()
        {
            if (!_readingSafe) return;
            _readingSafe = false;
            if (safe.IsOpen && CanEnter()) ShowContents();
        }

        private void ShowReport()
        {
            Enter(Panel.Report);
            int current = _question;
            _ui.ShowReport(_report, current, notebook.IsRecordUnlocked,
                answer => { if (_panel == Panel.Report) { _report.ChooseAnswer(current, answer); ShowReport(); } },
                evidence => { if (_panel == Panel.Report) { _report.ChooseEvidence(current, evidence, notebook.IsRecordUnlocked); ShowReport(); } },
                MoveQuestion, ConfirmReport, Close);
        }

        private void MoveQuestion(int direction)
        {
            int next = Mathf.Clamp(_question + direction, 0, CaseReport.Questions.Length - 1);
            if (_panel != Panel.Report || next == _question) return;
            _question = next;
            ShowReport();
        }

        private void ConfirmReport()
        {
            if (_panel != Panel.Report || !ReportIsComplete()) return;
            Enter(Panel.Confirm);
            _ui.ShowConfirmation(ShowReport, FileReport);
        }

        private bool ReportIsComplete()
        {
            return CanFileReport && _report.CompletedCount(notebook.IsRecordUnlocked) == CaseReport.Questions.Length;
        }

        private void FileReport()
        {
            if (_panel != Panel.Confirm || !ReportIsComplete()) return;
            GameAudioRouter.PlayReportSubmit();
            var score = _report.Grade();
            _score = score;
            _finishedAt = Time.realtimeSinceStartupAsDouble;
            SuppressGameplayHudForEnding();
            Enter(Panel.Ending);
            StartCoroutine(PlayEnding(score));
        }

        private void SuppressGameplayHudForEnding()
        {
            GameHudOverlay.Instance?.SetEndingHudSuppressed(true);
            GameFlowController.Instance?.HideStartHudImmediate();
            if (player != null)
            {
                var interactor = player.GetComponent<ClueInteractor>();
                if (interactor != null) interactor.ClearPromptAndFeedbackImmediate();
            }
        }

        private IEnumerator PlayEnding(CaseReport.Score score)
        {
            SuppressGameplayHudForEnding();
            _ui.BeginEnding(() => _skipEnding = true);
            EndingStarted?.Invoke(score.Ending);
            yield return Fade(0, 1, .55f);
            Transform marker = score.Ending == CaseEnding.True ? checkoutView :
                score.Ending == CaseEnding.Normal ? phoneView : elevatorView;
            player.enabled = false;
            var camera = player.GetComponentInChildren<Camera>().transform;
            Vector3 look = marker.forward;
            player.transform.rotation = Quaternion.LookRotation(new Vector3(look.x, 0, look.z));
            player.TeleportTo(marker.position - player.transform.TransformVector(camera.localPosition));
            camera.rotation = marker.rotation;
            ElevatorCab endingCab = null;
            if (score.Ending == CaseEnding.Bad)
            {
                foreach (ElevatorCab cab in FindObjectsByType<ElevatorCab>(FindObjectsSortMode.None))
                {
                    if (cab.FloorNumber != 4) continue;
                    endingCab = cab;
                    endingCab.SnapClosed();
                    break;
                }
            }
            AudioClip cue = score.Ending == CaseEnding.True ? checkoutCue :
                score.Ending == CaseEnding.Normal ? phoneCue : elevatorCue;
            if (cue != null)
            {
                if (GameAudioRouter.Instance != null)
                    GameAudioRouter.Instance.Play3D(cue, marker.position, 0.92f, 2f, 20f, isHorror: true);
                else
                    AudioSource.PlayClipAtPoint(cue, marker.position);
            }
            else if (score.Ending == CaseEnding.True)
                player.GetComponent<ClueInteractor>().RingCheckoutBell();
            _ui.SetEndingScene(score.Ending);
            yield return Fade(1, .06f, .75f);
            if (endingCab != null && !_skipEnding) StartCoroutine(endingCab.OpenDoor());
            float elapsed = 0;
            Vector3 openingPosition = camera.position;
            Vector3 shift = marker.forward * (score.Ending == CaseEnding.Bad ? .45f : .18f);
            while (!_skipEnding && elapsed < 3.2f)
            {
                elapsed += Time.unscaledDeltaTime;
                camera.position = openingPosition + shift * Mathf.SmoothStep(0, 1, elapsed / 3.2f);
                yield return null;
            }
            yield return Fade(.06f, 1, .7f);
            Enter(Panel.Results);
            var duration = System.TimeSpan.FromSeconds(System.Math.Max(0, _finishedAt - _startedAt));
            _ui.ShowResults(score, duration, EvidenceCount(EvidenceKind.Required), EvidenceCount(EvidenceKind.Optional),
                Restart, ReturnToMainMenu, OpenCreditsFromResults, () => Application.Quit());
        }

        private void OpenCreditsFromResults()
        {
            if (GameFlowController.Instance != null)
            {
                GameFlowController.Instance.OpenCredits();
            }
        }

        public void DebugShowResultsPreview(int endingIndex)
        {
            var score = endingIndex == 0
                ? new CaseReport.Score(5, 5, true)
                : endingIndex == 1
                    ? new CaseReport.Score(4, 3, true)
                    : new CaseReport.Score(2, 1, false);
            _score = score;
            Enter(Panel.Results);
            _ui.ShowResults(score, System.TimeSpan.FromMinutes(14.5), EvidenceCount(EvidenceKind.Required), EvidenceCount(EvidenceKind.Optional),
                Restart, ReturnToMainMenu, OpenCreditsFromResults, () => Application.Quit());
        }

        public void DebugClosePreview()
        {
            _score = null;
            GameHudOverlay.Instance?.SetEndingHudSuppressed(false);
            if (_panel != Panel.None)
            {
                _panel = Panel.None;
                _ui.Hide();
                player.SetNotebookOpen(false);
            }
        }

        private IEnumerator Fade(float start, float end, float seconds)
        {
            float elapsed = 0;
            while (!_skipEnding && elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                _ui.SetFade(Mathf.Lerp(start, end, elapsed / seconds));
                yield return null;
            }
            _ui.SetFade(end);
        }

        private void Restart()
        {
            if (_panel != Panel.Results || _restarting) return;
            _restarting = true;
            if (GameFlowController.Instance != null)
            {
                GameFlowController.Instance.RestartFromBeginning();
                return;
            }
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
        }

        private void ReturnToMainMenu()
        {
            if (_panel != Panel.Results || _restarting) return;
            _restarting = true;
            if (GameFlowController.Instance != null)
            {
                GameFlowController.Instance.ReturnToMainMenu();
                return;
            }
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
        }
    }
}
