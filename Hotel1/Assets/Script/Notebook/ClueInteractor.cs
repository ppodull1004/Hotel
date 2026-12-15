using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Hotel1.Elevator;
using Hotel1.Flow;
using Hotel1.Player;

namespace Hotel1.Notebook
{
    /// <summary>
    /// Raycasts from the player camera to inspect ClueInspectable objects with E.
    /// </summary>
    public class ClueInteractor : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private CaseNotebookController notebook;
        [SerializeField] private DocumentViewerController documentViewer;
        [SerializeField] private ElevatorManager elevatorManager;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private CaseFinaleController finale;
        [SerializeField] private GameObject checkoutBell;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private float inspectDistance = 2.8f;

        private ClueInspectable _currentTarget;
        private string _feedbackMessage;
        private float _feedbackTimer;
        private AudioClip _bellClip;
        private Coroutine _pendingDocument;

        public ClueInspectable CurrentTarget => _currentTarget;
        public event System.Action Inspected;
        public event System.Func<ClueInspectable, bool> InspectionReachRequested;

        public void Configure(
            Camera cam,
            CaseNotebookController nb,
            ElevatorManager elev,
            FirstPersonController fpc,
            TextMeshProUGUI prompt)
        {
            playerCamera = cam;
            notebook = nb;
            elevatorManager = elev;
            playerController = fpc;
            promptText = prompt;
        }

        public void ConfigureDocumentViewer(DocumentViewerController viewer)
        {
            documentViewer = viewer;
        }

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }
            if (notebook == null)
            {
                notebook = FindFirstObjectByType<CaseNotebookController>();
            }
            if (documentViewer == null)
            {
                documentViewer = FindFirstObjectByType<DocumentViewerController>();
            }
            if (elevatorManager == null)
            {
                elevatorManager = FindFirstObjectByType<ElevatorManager>();
            }
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }
        }

        private void Start()
        {
            if (promptText != null)
            {
                GameHudOverlay.Ensure(promptText.canvas, promptText.font);
                StylePromptPill();
            }
            if (!GameFlowController.HasActiveInstance && notebook != null && notebook.IsRecordUnlocked("E00"))
            {
                _feedbackMessage = "의뢰인 편지 확보  ·  N 사건 수첩";
                _feedbackTimer = 5f;
            }
        }

        private void StylePromptPill()
        {
            if (promptText == null) return;
            var rt = promptText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 184f); // Safely above HorrorSubtitle (96) & ElevatorBar (22)
            rt.sizeDelta = new Vector2(560f, 64f);
            promptText.fontSize = 21f;
            promptText.fontStyle = FontStyles.Bold;
            promptText.color = NotebookVisualSkin.Ivory;
            promptText.alignment = TextAlignmentOptions.Center;

            // Add subtle dark backing panel behind prompt text for high readability on both dark & bright backgrounds
            Transform existingBg = rt.Find("PromptPillBg");
            if (existingBg == null)
            {
                var bgGo = new GameObject("PromptPillBg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var brt = (RectTransform)bgGo.transform;
                brt.SetParent(rt, false);
                brt.SetAsFirstSibling();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = new Vector2(-18f, -4f);
                brt.offsetMax = new Vector2(18f, 4f);
                var img = bgGo.GetComponent<UnityEngine.UI.Image>();
                img.sprite = NotebookVisualSkin.SolidSprite;
                img.color = new Color32(16, 15, 14, 212);
                img.raycastTarget = false;

                var barGo = new GameObject("PromptAccent", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var art = (RectTransform)barGo.transform;
                art.SetParent(brt, false);
                art.anchorMin = new Vector2(0f, 0f);
                art.anchorMax = new Vector2(0f, 1f);
                art.pivot = new Vector2(0f, 0.5f);
                art.sizeDelta = new Vector2(3f, 0f);
                var barImg = barGo.GetComponent<UnityEngine.UI.Image>();
                barImg.sprite = NotebookVisualSkin.SolidSprite;
                barImg.color = NotebookVisualSkin.Brass;
                barImg.raycastTarget = false;
            }
        }

        private void Update()
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= Time.deltaTime;
                if (_feedbackTimer <= 0f)
                {
                    _feedbackMessage = null;
                }
            }

            if (GameFlowController.IsGameplayBlocked ||
                (finale != null && finale.BlocksInput) ||
                (notebook != null && notebook.IsOpen) ||
                (documentViewer != null && documentViewer.IsOpen) ||
                (elevatorManager != null && elevatorManager.IsTransitioning))
            {
                _currentTarget = null;
                GameHudOverlay.Instance?.UpdateCrosshair(false, false);
                UpdatePromptUI();
                return;
            }

            UpdateTarget();
            GameHudOverlay.Instance?.UpdateCrosshair(true, _currentTarget != null);
            UpdatePromptUI();

            Keyboard keyboard = Keyboard.current;
            if (_currentTarget != null && keyboard != null && keyboard.eKey.wasPressedThisFrame &&
                !keyboard.nKey.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame)
            {
                InspectTarget(_currentTarget);
            }
        }

        public bool InspectTarget(ClueInspectable target)
        {
            if (GameFlowController.IsGameplayBlocked || _pendingDocument != null) return false;
            if (target == null || notebook == null)
            {
                return false;
            }
            if (notebook.IsOpen || (documentViewer != null && documentViewer.IsOpen) ||
                (elevatorManager != null && elevatorManager.IsTransitioning) || (finale != null && finale.BlocksInput))
            {
                return false;
            }

            CaseRecordData record = notebook.GetRecordById(target.RecordId);
            if (target.InteractionType == ClueInteractionType.Safe)
            {
                bool opened = finale != null && finale.OpenSafe(target);
                if (opened) Inspected?.Invoke();
                return opened;
            }
            if (record != null && record.requiresSafeOpening) return false;
            if (target.InteractionType == ClueInteractionType.Report)
            {
                if (finale == null) return false;
                if (finale.OpenReport())
                {
                    Inspected?.Invoke();
                    return true;
                }
                if (documentViewer != null)
                {
                    var required = finale.EvidenceCount(EvidenceKind.Required);
                    documentViewer.OpenDocument("최종 사건 보고서",
                        $"필수 증거 {required.Found} / {required.Total}\n\n필수 증거를 모두 확인한 뒤 프런트 데스크나 사건 수첩에서 보고서를 작성할 수 있다.",
                        "1층 · 프런트 데스크", false);
                }
                return false;
            }

            switch (target.InteractionType)
            {
                case ClueInteractionType.Bell:
                    PlayServiceBellChime(target.gameObject);
                    _feedbackMessage = string.IsNullOrEmpty(target.DocBody)
                        ? "딩— 프런트 호출벨이 울렸다."
                        : target.DocBody;
                    _feedbackTimer = 2.2f;
                    UpdatePromptUI();
                    InspectionReachRequested?.Invoke(target);
                    Inspected?.Invoke();
                    return false;

                case ClueInteractionType.Observation:
                {
                    bool newlyUnlocked = target.RecordInNotebook &&
                                         !string.IsNullOrEmpty(target.RecordId) &&
                                         notebook.TryUnlockRecord(target.RecordId);
                    if (!string.IsNullOrEmpty(target.GoalId))
                    {
                        notebook.TryUnlockGoal(target.GoalId);
                    }
                    if (target.name.IndexOf("Phone", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        GameAudioRouter.PlayFrontPhoneClick(target.transform.position);
                    }
                    if (newlyUnlocked)
                    {
                        GameAudioRouter.PlayClueAcquired();
                        GameHudOverlay.Instance?.ShowToast("현장 관찰 기록 · 수첩에 추가됨", target.PromptLabel);
                    }
                    string obs = record != null ? record.body : target.DocBody;
                    if (string.IsNullOrEmpty(obs)) obs = "특이사항을 확인했다.";
                    _feedbackMessage = newlyUnlocked ? $"{obs}\n수첩에 기록됨" : obs;
                    _feedbackTimer = 2.6f;
                    UpdatePromptUI();
                    InspectionReachRequested?.Invoke(target);
                    Inspected?.Invoke();
                    return newlyUnlocked;
                }

                default:
                {
                    string title = record != null ? record.title :
                        (string.IsNullOrEmpty(target.DocTitle) ? target.PromptLabel : target.DocTitle);
                    string body = record != null ? record.body : target.DocBody;
                    string source = record != null ? notebook.GetEffectiveSource(record) : target.DocSource;

                    bool newlyUnlocked = target.RecordInNotebook &&
                                         !string.IsNullOrEmpty(target.RecordId) &&
                                         notebook.TryUnlockRecord(target.RecordId);
                    if (!string.IsNullOrEmpty(target.GoalId))
                    {
                        notebook.TryUnlockGoal(target.GoalId);
                    }

                    bool reachShown = InspectionReachRequested?.Invoke(target) == true;
                    if (documentViewer != null)
                    {
                        if (newlyUnlocked && reachShown && isActiveAndEnabled)
                            _pendingDocument = StartCoroutine(RevealDocumentAfterReach(title, body, source));
                        else
                            documentViewer.OpenDocument(title, body, source, newlyUnlocked);
                        _feedbackMessage = null;
                        _feedbackTimer = 0f;
                    }
                    else
                    {
                        _feedbackMessage = newlyUnlocked
                            ? "수첩에 기록됨"
                            : "문서를 다시 확인했다.";
                        _feedbackTimer = 2.0f;
                    }

                    UpdatePromptUI();
                    Inspected?.Invoke();
                    return newlyUnlocked;
                }
            }
        }

        private System.Collections.IEnumerator RevealDocumentAfterReach(string title, string body, string source)
        {
            float revealAt = Time.time + TrueFirstPersonBodyController.DocumentRevealDelay;
            do
            {
                yield return null;
                // The clue is already acquired. A newly opened modal takes priority.
                if (GameFlowController.IsGameplayBlocked || documentViewer == null || documentViewer.IsOpen ||
                    (notebook != null && notebook.IsOpen) || (finale != null && finale.BlocksInput) ||
                    (elevatorManager != null && elevatorManager.IsTransitioning))
                {
                    _pendingDocument = null;
                    yield break;
                }
            } while (Time.time < revealAt);

            _pendingDocument = null;
            documentViewer.OpenDocument(title, body, source, true);
        }

        private void OnDisable()
        {
            if (_pendingDocument == null) return;
            StopCoroutine(_pendingDocument);
            _pendingDocument = null;
        }

        internal void RingCheckoutBell()
        {
            if (checkoutBell != null) PlayServiceBellChime(checkoutBell);
        }

        public void ClearPromptAndFeedbackImmediate()
        {
            _currentTarget = null;
            _feedbackMessage = null;
            _feedbackTimer = 0f;
            if (promptText != null)
            {
                promptText.text = string.Empty;
                promptText.gameObject.SetActive(false);
            }
        }

        private void PlayServiceBellChime(GameObject targetGo)
        {
            if (GameAudioRouter.Instance != null &&
                GameAudioRouter.Instance.Library != null &&
                GameAudioRouter.Instance.Library.sfxServiceBell != null)
            {
                GameAudioRouter.PlayServiceBellAt(targetGo.transform.position, 0.90f);
                return;
            }

            AudioSource source = targetGo.GetComponent<AudioSource>();
            if (source == null)
            {
                source = targetGo.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0.5f;
            }

            if (_bellClip == null)
            {
                const int sampleRate = 44100;
                const float duration = 0.45f;
                int samples = Mathf.RoundToInt(sampleRate * duration);
                float[] data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Exp(-7.5f * t);
                    data[i] = env * 0.35f * (Mathf.Sin(2f * Mathf.PI * 1046.5f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * 1567.98f * t));
                }
                _bellClip = AudioClip.Create("ServiceBellChime", samples, 1, sampleRate, false);
                _bellClip.SetData(data, 0);
            }

            GameAudioRouter.PlaySfx(source, _bellClip, 1f);
        }

        private void UpdateTarget()
        {
            _currentTarget = null;
            if (playerCamera == null)
            {
                return;
            }

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, inspectDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                _currentTarget = hit.collider.GetComponentInParent<ClueInspectable>();
            }
        }

        private void UpdatePromptUI()
        {
            if (promptText == null)
            {
                return;
            }

            if (GameFlowController.IsGameplayBlocked ||
                (finale != null && finale.BlocksInput) ||
                (notebook != null && notebook.IsOpen) ||
                (documentViewer != null && documentViewer.IsOpen))
            {
                promptText.gameObject.SetActive(false);
                return;
            }

            if (_currentTarget != null)
            {
                string status = notebook != null && notebook.IsRecordUnlocked(_currentTarget.RecordId)
                    ? "  ·  기록됨" : string.Empty;
                string prompt = $"E  {_currentTarget.PromptLabel}{status}";
                promptText.text = string.IsNullOrEmpty(_feedbackMessage) ? prompt : $"{prompt}\n{_feedbackMessage}";
                promptText.gameObject.SetActive(true);
            }
            else if (!string.IsNullOrEmpty(_feedbackMessage))
            {
                promptText.text = _feedbackMessage;
                promptText.gameObject.SetActive(true);
            }
            else
            {
                promptText.gameObject.SetActive(false);
            }
        }
    }
}
