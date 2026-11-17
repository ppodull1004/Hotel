using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Hotel1.Elevator;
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
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private float inspectDistance = 2.8f;

        private ClueInspectable _currentTarget;
        private string _feedbackMessage;
        private float _feedbackTimer;
        private AudioClip _bellClip;

        public ClueInspectable CurrentTarget => _currentTarget;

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

            if ((notebook != null && notebook.IsOpen) ||
                (documentViewer != null && documentViewer.IsOpen) ||
                (elevatorManager != null && elevatorManager.IsTransitioning))
            {
                _currentTarget = null;
                UpdatePromptUI();
                return;
            }

            UpdateTarget();
            UpdatePromptUI();

            if (_currentTarget != null &&
                Keyboard.current != null &&
                Keyboard.current.eKey.wasPressedThisFrame)
            {
                InspectTarget(_currentTarget);
            }
        }

        public bool InspectTarget(ClueInspectable target)
        {
            if (target == null || notebook == null)
            {
                return false;
            }
            if (notebook.IsOpen || (documentViewer != null && documentViewer.IsOpen))
            {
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
                    string obs = string.IsNullOrEmpty(target.DocBody) ? "특이사항을 확인했다." : target.DocBody;
                    if (target.RecordId == "clue_304_extension_phone" && notebook.IsRecordUnlocked("clue_2f_park_memo"))
                    {
                        obs += "\n참고: 204호 메모의 '마지막 전화의 내선 기록 확인'은 402호에서 확인 필요.";
                    }
                    _feedbackMessage = newlyUnlocked ? $"{obs}\n수첩에 기록됨" : obs;
                    _feedbackTimer = 2.6f;
                    UpdatePromptUI();
                    return newlyUnlocked;
                }

                default:
                {
                    CaseRecordData rec = !string.IsNullOrEmpty(target.RecordId)
                        ? notebook.GetRecordById(target.RecordId)
                        : null;
                    string title = !string.IsNullOrEmpty(target.DocTitle)
                        ? target.DocTitle
                        : (rec != null ? rec.title : target.PromptLabel);
                    string body = !string.IsNullOrEmpty(target.DocBody)
                        ? target.DocBody
                        : (rec != null ? rec.body : string.Empty);
                    string source = !string.IsNullOrEmpty(target.DocSource)
                        ? target.DocSource
                        : (rec != null ? rec.sourceOrLocation : string.Empty);

                    bool newlyUnlocked = target.RecordInNotebook &&
                                         !string.IsNullOrEmpty(target.RecordId) &&
                                         notebook.TryUnlockRecord(target.RecordId);
                    if (!string.IsNullOrEmpty(target.GoalId))
                    {
                        notebook.TryUnlockGoal(target.GoalId);
                    }

                    if (documentViewer != null)
                    {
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
                    return newlyUnlocked;
                }
            }
        }

        private void PlayServiceBellChime(GameObject targetGo)
        {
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

            source.PlayOneShot(_bellClip);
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

            if ((notebook != null && notebook.IsOpen) ||
                (documentViewer != null && documentViewer.IsOpen))
            {
                promptText.gameObject.SetActive(false);
                return;
            }

            if (!string.IsNullOrEmpty(_feedbackMessage))
            {
                promptText.text = _feedbackMessage;
                promptText.gameObject.SetActive(true);
            }
            else if (_currentTarget != null)
            {
                promptText.text = $"E {_currentTarget.PromptLabel}";
                promptText.gameObject.SetActive(true);
            }
            else
            {
                promptText.gameObject.SetActive(false);
            }
        }
    }
}
