using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Hotel1.Elevator;
using Hotel1.Player;

namespace Hotel1.Notebook
{
    /// <summary>
    /// Raycasts from the player camera to inspect ClueInspectable objects with [E].
    /// </summary>
    public class ClueInteractor : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private CaseNotebookController notebook;
        [SerializeField] private ElevatorManager elevatorManager;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private float inspectDistance = 2.8f;

        private ClueInspectable _currentTarget;
        private string _feedbackMessage;
        private float _feedbackTimer;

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

            bool newlyUnlocked = notebook.TryUnlockRecord(target.RecordId);
            _feedbackMessage = newlyUnlocked
                ? "사건 수첩에 새 기록이 추가되었습니다."
                : "이미 사건 수첩에 기록된 단서입니다.";
            _feedbackTimer = 2.0f;
            UpdatePromptUI();
            return newlyUnlocked;
        }

        private void UpdateTarget()
        {
            _currentTarget = null;
            if (playerCamera == null)
            {
                return;
            }

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, inspectDistance))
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

            if (notebook != null && notebook.IsOpen)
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
                promptText.text = $"[E] {_currentTarget.PromptLabel}";
                promptText.gameObject.SetActive(true);
            }
            else
            {
                promptText.gameObject.SetActive(false);
            }
        }
    }
}
