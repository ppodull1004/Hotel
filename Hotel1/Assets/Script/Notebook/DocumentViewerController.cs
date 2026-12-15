using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Hotel1.Flow;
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
        [SerializeField] private CaseFinaleController finale;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI sourceText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private TextMeshProUGUI recordedBadgeText;

        private bool _isOpen;
        private int _closedFrame = -1;
        private CursorLockMode _previousCursorLockMode = CursorLockMode.Locked;
        private bool _previousCursorVisible;
        private ScrollRect _bodyScroll;

        public bool IsOpen => _isOpen;
        public bool ClosedThisFrame => _closedFrame == Time.frameCount;
        public event System.Action Closed;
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
            ConfigureBodyScroll();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (GameFlowController.IsGameplayBlocked || !_isOpen || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseDocument();
            }
        }

        public bool OpenDocument(string title, string body, string source, bool newlyRecorded, bool replacingFinale = false)
        {
            if (GameFlowController.IsGameplayBlocked) return false;
            if (_isOpen) return false;
            if (notebookController != null && notebookController.IsOpen) return false;
            if (finale != null && (finale.IsOpen || (finale.BlocksInput && !replacingFinale))) return false;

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
            if (_bodyScroll != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(bodyText.rectTransform);
                _bodyScroll.StopMovement();
                _bodyScroll.verticalNormalizedPosition = 1f;
            }
            return true;
        }

        private void ConfigureBodyScroll()
        {
            if (bodyText == null || _bodyScroll != null) return;

            RectTransform body = bodyText.rectTransform;
            var viewportObject = new GameObject("DocumentScroll", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect));
            var viewport = (RectTransform)viewportObject.transform;
            viewport.SetParent(body.parent, false);
            viewport.SetSiblingIndex(body.GetSiblingIndex());
            viewport.anchorMin = body.anchorMin;
            viewport.anchorMax = body.anchorMax;
            viewport.pivot = body.pivot;
            viewport.anchoredPosition = body.anchoredPosition;
            viewport.sizeDelta = body.sizeDelta;
            viewportObject.GetComponent<Image>().color = Color.clear;

            body.SetParent(viewport, false);
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = Vector2.one;
            body.pivot = new Vector2(0.5f, 1f);
            body.anchoredPosition = Vector2.zero;
            body.sizeDelta = Vector2.zero;
            bodyText.alignment = TextAlignmentOptions.TopLeft;
            bodyText.enableAutoSizing = false;
            bodyText.overflowMode = TextOverflowModes.Overflow;
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            var fitter = body.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _bodyScroll = viewportObject.GetComponent<ScrollRect>();
            _bodyScroll.viewport = viewport;
            _bodyScroll.content = body;
            _bodyScroll.horizontal = false;
            _bodyScroll.movementType = ScrollRect.MovementType.Clamped;
            _bodyScroll.scrollSensitivity = 36f;
        }

        public void CloseDocument()
        {
            if (!_isOpen) return;

            _isOpen = false;
            _closedFrame = Time.frameCount;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (playerController != null) playerController.SetNotebookOpen(false);

            Cursor.lockState = _previousCursorLockMode;
            Cursor.visible = _previousCursorVisible;
            Closed?.Invoke();
        }
    }
}
