using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Hotel1.Player;

namespace Hotel1.Notebook
{
    /// <summary>
    /// Displays inspected documents and observations in a modal panel without overlapping the Case Notebook.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class DocumentViewerController : MonoBehaviour
    {
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private CaseNotebookController notebookController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI sourceText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private TextMeshProUGUI recordedBadgeText;

        private bool _isOpen;
        private CursorLockMode _previousCursorLockMode = CursorLockMode.Locked;
        private bool _previousCursorVisible;

        public bool IsOpen => _isOpen;
        public string CurrentTitle => titleText != null ? titleText.text : string.Empty;
        public string CurrentSource => sourceText != null ? sourceText.text : string.Empty;
        public string CurrentBody => bodyText != null ? bodyText.text : string.Empty;

        public void ConfigureUI(
            FirstPersonController fpc,
            CaseNotebookController nb,
            GameObject root,
            TextMeshProUGUI title,
            TextMeshProUGUI source,
            TextMeshProUGUI body,
            TextMeshProUGUI badge)
        {
            playerController = fpc;
            notebookController = nb;
            panelRoot = root;
            titleText = title;
            sourceText = source;
            bodyText = body;
            recordedBadgeText = badge;
        }

        private void Awake()
        {
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (notebookController == null) notebookController = FindFirstObjectByType<CaseNotebookController>();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (!_isOpen || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseDocument();
            }
        }

        public bool OpenDocument(string title, string body, string source, bool newlyRecorded)
        {
            if (_isOpen) return false;
            if (notebookController != null && notebookController.IsOpen) return false;

            _previousCursorLockMode = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _isOpen = true;
            if (playerController != null) playerController.SetNotebookOpen(true);

            if (titleText != null) titleText.text = title ?? string.Empty;
            if (sourceText != null) sourceText.text = string.IsNullOrEmpty(source) ? string.Empty : $"출처: {source}";
            if (bodyText != null) bodyText.text = body ?? string.Empty;
            if (recordedBadgeText != null)
            {
                recordedBadgeText.gameObject.SetActive(newlyRecorded);
                if (newlyRecorded) recordedBadgeText.text = "수첩에 기록됨";
            }

            if (panelRoot != null) panelRoot.SetActive(true);
            return true;
        }

        public void CloseDocument()
        {
            if (!_isOpen) return;

            _isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (playerController != null) playerController.SetNotebookOpen(false);

            Cursor.lockState = _previousCursorLockMode;
            Cursor.visible = _previousCursorVisible;
        }
    }
}
