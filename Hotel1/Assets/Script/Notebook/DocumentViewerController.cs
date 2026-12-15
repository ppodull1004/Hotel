using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Hotel1.Flow;
using Hotel1.Player;

namespace Hotel1.Notebook
{
    public enum DocumentVisualStyle
    {
        OfficialReport = 0,
        Ledger = 1,
        Receipt = 2,
        MessageLog = 3,
        PersonalMemo = 4
    }

    /// <summary>
    /// Displays inspected documents and observations in a modal panel without overlapping the Case Notebook.
    /// PHASE F: Applies cohesive, document-type-aware archival stationery styling while preserving all official content.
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

        // PHASE F editorial styling elements
        private Image _scrimBg;
        private RectTransform _sheetCard;
        private Image _sheetBg;
        private Image _topAccentBar;
        private Image _leftRuleBar;
        private Image _headerDivider;
        private TextMeshProUGUI _typeEyebrowText;
        private TextMeshProUGUI _footerHintText;
        private bool _skinBuilt;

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
            BuildEditorialDocumentSkin();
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

            ApplyStyleForDocument(title, source);

            if (titleText != null) titleText.text = title ?? string.Empty;
            if (sourceText != null) sourceText.text = string.IsNullOrEmpty(source) ? string.Empty : $"출처 · {source}";
            if (bodyText != null) bodyText.text = body ?? string.Empty;
            if (recordedBadgeText != null)
            {
                recordedBadgeText.gameObject.SetActive(newlyRecorded);
                if (newlyRecorded) recordedBadgeText.text = "수첩에 기록됨";
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                panelRoot.transform.SetAsLastSibling();
            }
            GameAudioRouter.PlayPaperRustle();
            if (newlyRecorded)
            {
                GameAudioRouter.PlayClueAcquired();
                GameHudOverlay.Instance?.ShowToast("신규 단서 확보 · 수첩에 기록됨", title ?? string.Empty, isDeduction: false);
            }
            if (_bodyScroll != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(bodyText.rectTransform);
                _bodyScroll.StopMovement();
                _bodyScroll.verticalNormalizedPosition = 1f;
            }
            return true;
        }

        public static DocumentVisualStyle ClassifyDocumentStyle(string title, string source)
        {
            string combined = ((title ?? string.Empty) + " " + (source ?? string.Empty));
            if (combined.Contains("영수증") || combined.Contains("정산"))
                return DocumentVisualStyle.Receipt;
            if (combined.Contains("메시지") || combined.Contains("문자"))
                return DocumentVisualStyle.MessageLog;
            if (combined.Contains("장부") || combined.Contains("배정표") || combined.Contains("근무표") || combined.Contains("지급 기록") || combined.Contains("운행 기록"))
                return DocumentVisualStyle.Ledger;
            if (combined.Contains("편지") || combined.Contains("메모") || combined.Contains("인계표") || combined.Contains("안내"))
                return DocumentVisualStyle.PersonalMemo;
            return DocumentVisualStyle.OfficialReport;
        }

        private void BuildEditorialDocumentSkin()
        {
            if (_skinBuilt || panelRoot == null) return;
            _skinBuilt = true;

            TMP_FontAsset font = titleText != null ? titleText.font : (bodyText != null ? bodyText.font : null);

            // Make panelRoot full-screen translucent scrim
            var rootRt = panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            _scrimBg = panelRoot.GetComponent<Image>();
            if (_scrimBg == null) _scrimBg = panelRoot.AddComponent<Image>();
            _scrimBg.sprite = NotebookVisualSkin.SolidSprite;
            _scrimBg.color = new Color32(8, 9, 12, 206);

            // Create centered archival document sheet
            var sheetGo = new GameObject("DocumentSheet", typeof(RectTransform), typeof(Image));
            _sheetCard = (RectTransform)sheetGo.transform;
            _sheetCard.SetParent(rootRt, false);
            _sheetCard.anchorMin = _sheetCard.anchorMax = _sheetCard.pivot = new Vector2(0.5f, 0.5f);
            _sheetCard.anchoredPosition = Vector2.zero;
            _sheetCard.sizeDelta = new Vector2(860f, 740f);

            _sheetBg = sheetGo.GetComponent<Image>();
            _sheetBg.sprite = NotebookVisualSkin.PaperGrainSprite;
            _sheetBg.type = Image.Type.Tiled;
            _sheetBg.color = NotebookVisualSkin.PaperRight;

            // Top accent band
            var topGo = new GameObject("TopAccent", typeof(RectTransform), typeof(Image));
            var trt = (RectTransform)topGo.transform;
            trt.SetParent(_sheetCard, false);
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(0f, 6f);
            _topAccentBar = topGo.GetComponent<Image>();
            _topAccentBar.sprite = NotebookVisualSkin.SolidSprite;
            _topAccentBar.raycastTarget = false;

            // Subtle left spine/margin accent
            var leftGo = new GameObject("LeftRule", typeof(RectTransform), typeof(Image));
            var lrt = (RectTransform)leftGo.transform;
            lrt.SetParent(_sheetCard, false);
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 0.5f);
            lrt.anchoredPosition = new Vector2(24f, 0f);
            lrt.sizeDelta = new Vector2(2f, -48f);
            _leftRuleBar = leftGo.GetComponent<Image>();
            _leftRuleBar.sprite = NotebookVisualSkin.SolidSprite;
            _leftRuleBar.color = new Color32(170, 154, 128, 120);
            _leftRuleBar.raycastTarget = false;

            // Document classification eyebrow (generic archival label only)
            var eyeGo = new GameObject("DocTypeEyebrow", typeof(RectTransform), typeof(TextMeshProUGUI));
            var ert = (RectTransform)eyeGo.transform;
            ert.SetParent(_sheetCard, false);
            ert.anchorMin = new Vector2(0f, 1f);
            ert.anchorMax = new Vector2(1f, 1f);
            ert.pivot = new Vector2(0.5f, 1f);
            ert.anchoredPosition = new Vector2(0f, -24f);
            ert.sizeDelta = new Vector2(-104f, 24f);
            _typeEyebrowText = eyeGo.GetComponent<TextMeshProUGUI>();
            if (font != null) _typeEyebrowText.font = font;
            _typeEyebrowText.fontSize = 14f;
            _typeEyebrowText.fontStyle = FontStyles.Bold;
            _typeEyebrowText.alignment = TextAlignmentOptions.MidlineLeft;
            _typeEyebrowText.raycastTarget = false;

            // Header divider
            var divGo = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image));
            var drt = (RectTransform)divGo.transform;
            drt.SetParent(_sheetCard, false);
            drt.anchorMin = new Vector2(0f, 1f);
            drt.anchorMax = new Vector2(1f, 1f);
            drt.pivot = new Vector2(0.5f, 1f);
            drt.anchoredPosition = new Vector2(0f, -138f);
            drt.sizeDelta = new Vector2(-104f, 1.5f);
            _headerDivider = divGo.GetComponent<Image>();
            _headerDivider.sprite = NotebookVisualSkin.SolidSprite;
            _headerDivider.color = NotebookVisualSkin.PaperRule;
            _headerDivider.raycastTarget = false;

            // Re-parent existing text elements cleanly into DocumentSheet
            if (titleText != null)
            {
                var rt = titleText.rectTransform;
                rt.SetParent(_sheetCard, false);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -50f);
                rt.sizeDelta = new Vector2(-104f, 48f);
                titleText.fontSize = 30f;
                titleText.fontStyle = FontStyles.Bold;
                titleText.alignment = TextAlignmentOptions.MidlineLeft;
                titleText.enableAutoSizing = true;
                titleText.fontSizeMin = 22f;
                titleText.fontSizeMax = 30f;
            }

            if (sourceText != null)
            {
                var rt = sourceText.rectTransform;
                rt.SetParent(_sheetCard, false);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -102f);
                rt.sizeDelta = new Vector2(-104f, 28f);
                sourceText.fontSize = 16.5f;
                sourceText.alignment = TextAlignmentOptions.MidlineLeft;
            }

            if (recordedBadgeText != null)
            {
                var rt = recordedBadgeText.rectTransform;
                rt.SetParent(_sheetCard, false);
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-52f, -22f);
                rt.sizeDelta = new Vector2(180f, 28f);
                recordedBadgeText.fontSize = 15f;
                recordedBadgeText.fontStyle = FontStyles.Bold;
                recordedBadgeText.alignment = TextAlignmentOptions.MidlineRight;
            }

            if (_bodyScroll != null)
            {
                var vrt = _bodyScroll.viewport;
                vrt.SetParent(_sheetCard, false);
                vrt.anchorMin = Vector2.zero;
                vrt.anchorMax = Vector2.one;
                vrt.offsetMin = new Vector2(52f, 66f);
                vrt.offsetMax = new Vector2(-52f, -154f);
            }
            if (bodyText != null)
            {
                bodyText.fontSize = 20f;
                bodyText.lineSpacing = 12f;
            }

            // Hide legacy DocHint child if still on panelRoot and create clean footer bar inside sheet
            Transform legacyHint = rootRt.Find("DocHint");
            if (legacyHint != null) legacyHint.gameObject.SetActive(false);

            var footGo = new GameObject("SheetFooterHint", typeof(RectTransform), typeof(TextMeshProUGUI));
            var frt = (RectTransform)footGo.transform;
            frt.SetParent(_sheetCard, false);
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 0f);
            frt.pivot = new Vector2(0.5f, 0f);
            frt.anchoredPosition = new Vector2(0f, 18f);
            frt.sizeDelta = new Vector2(-104f, 30f);
            _footerHintText = footGo.GetComponent<TextMeshProUGUI>();
            if (font != null) _footerHintText.font = font;
            _footerHintText.text = "마우스 휠로 본문 스크롤   ·   Esc 닫기";
            _footerHintText.fontSize = 15f;
            _footerHintText.alignment = TextAlignmentOptions.MidlineRight;
            _footerHintText.raycastTarget = false;
        }

        private void ApplyStyleForDocument(string title, string source)
        {
            if (!_skinBuilt || _sheetCard == null) return;
            DocumentVisualStyle style = ClassifyDocumentStyle(title, source);

            Color paperColor;
            Color accentColor;
            Color primaryInk;
            Color secondaryInk;
            string eyebrow;
            Vector2 cardSize;

            switch (style)
            {
                case DocumentVisualStyle.Ledger:
                    paperColor = new Color32(238, 232, 214, 255);
                    accentColor = new Color32(126, 94, 48, 255);
                    primaryInk = NotebookVisualSkin.InkDark;
                    secondaryInk = NotebookVisualSkin.InkMuted;
                    eyebrow = "HOTEL LEDGER   ·   장부 기록";
                    cardSize = new Vector2(920f, 760f);
                    break;

                case DocumentVisualStyle.Receipt:
                    paperColor = new Color32(244, 242, 235, 255);
                    accentColor = new Color32(90, 96, 102, 255);
                    primaryInk = new Color32(28, 30, 32, 255);
                    secondaryInk = new Color32(92, 96, 100, 255);
                    eyebrow = "RECEIPT SLIP   ·   영수증 · 정산 기록";
                    cardSize = new Vector2(600f, 700f);
                    break;

                case DocumentVisualStyle.MessageLog:
                    paperColor = new Color32(26, 30, 36, 252);
                    accentColor = NotebookVisualSkin.Brass;
                    primaryInk = NotebookVisualSkin.Ivory;
                    secondaryInk = NotebookVisualSkin.MutedLight;
                    eyebrow = "MESSAGE TRANSCRIPT   ·   메시지 기록";
                    cardSize = new Vector2(760f, 700f);
                    break;

                case DocumentVisualStyle.PersonalMemo:
                    paperColor = new Color32(239, 229, 206, 255);
                    accentColor = new Color32(142, 74, 48, 255);
                    primaryInk = NotebookVisualSkin.InkDark;
                    secondaryInk = NotebookVisualSkin.InkMuted;
                    eyebrow = "PERSONAL RECORD   ·   수기 기록 · 편지";
                    cardSize = new Vector2(820f, 740f);
                    break;

                default: // OfficialReport
                    paperColor = new Color32(242, 239, 230, 255);
                    accentColor = NotebookVisualSkin.InkSlate;
                    primaryInk = NotebookVisualSkin.InkDark;
                    secondaryInk = NotebookVisualSkin.InkSlate;
                    eyebrow = "CASE DOCUMENT   ·   공식 수사 · 운영 기록";
                    cardSize = new Vector2(860f, 750f);
                    break;
            }

            _sheetCard.sizeDelta = cardSize;
            _sheetBg.color = paperColor;
            _topAccentBar.color = accentColor;
            _leftRuleBar.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.32f);
            _headerDivider.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.45f);
            _typeEyebrowText.text = eyebrow;
            _typeEyebrowText.color = accentColor;

            if (titleText != null) titleText.color = primaryInk;
            if (sourceText != null) sourceText.color = secondaryInk;
            if (bodyText != null) bodyText.color = primaryInk;
            if (recordedBadgeText != null)
            {
                recordedBadgeText.color = style == DocumentVisualStyle.MessageLog
                    ? NotebookVisualSkin.Brass
                    : NotebookVisualSkin.InkForest;
            }
            if (_footerHintText != null) _footerHintText.color = secondaryInk;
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
            GameAudioRouter.PlayUiCancel();
            if (panelRoot != null) panelRoot.SetActive(false);
            if (playerController != null) playerController.SetNotebookOpen(false);

            Cursor.lockState = _previousCursorLockMode;
            Cursor.visible = _previousCursorVisible;
            Closed?.Invoke();
        }
    }
}
