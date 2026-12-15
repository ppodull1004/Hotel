using System.Collections;
using System.Collections.Generic;
using Hotel1.Elevator;
using Hotel1.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hotel1.Notebook
{
    /// <summary>
    /// Unified, non-overlapping in-game HUD overlay:
    /// - Center crosshair dot (subtle ivory, turns brass on inspectable target)
    /// - Top-right notification toast (clue acquired / notebook updated / deduction matched)
    /// - Bottom-center elevator floor selector bar (replaces legacy IMGUI box)
    /// Carefully spaced vertically so Crosshair, Interaction Prompt, Horror Subtitle, and Elevator Bar never overlap.
    /// </summary>
    public sealed class GameHudOverlay : MonoBehaviour
    {
        public static GameHudOverlay Instance { get; private set; }

        private Canvas _canvas;
        private TMP_FontAsset _font;

        // Crosshair
        private GameObject _crosshairRoot;
        private RectTransform _crosshairInner;
        private Image _crosshairDot;
        private Image _crosshairRing;

        // Top-right toast
        private CanvasGroup _toastGroup;
        private Image _toastAccent;
        private TextMeshProUGUI _toastEyebrow;
        private TextMeshProUGUI _toastBody;
        private readonly Queue<(string eyebrow, string body, Color accent)> _toastQueue = new Queue<(string, string, Color)>();
        private Coroutine _toastCo;

        // Bottom-center elevator bar
        private GameObject _elevatorBarRoot;
        private TextMeshProUGUI _elevatorStatusText;
        private readonly Image[] _floorChipBg = new Image[4];
        private readonly TextMeshProUGUI[] _floorChipTxt = new TextMeshProUGUI[4];

        // Suppressed during Ending cinematic & Results screen
        private bool _endingHudSuppressed;
        public bool IsEndingHudSuppressed => _endingHudSuppressed;

        public void SetEndingHudSuppressed(bool suppressed)
        {
            _endingHudSuppressed = suppressed;
            if (suppressed)
            {
                ClearToastsImmediate();
                if (_crosshairRoot != null) _crosshairRoot.SetActive(false);
                if (_elevatorBarRoot != null) _elevatorBarRoot.SetActive(false);
            }
        }

        public static GameHudOverlay Ensure(Canvas parentCanvas, TMP_FontAsset font)
        {
            if (Instance != null) return Instance;
            var host = parentCanvas != null ? parentCanvas.gameObject : new GameObject("GameHudOverlayHost");
            var existing = host.GetComponent<GameHudOverlay>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var hud = host.AddComponent<GameHudOverlay>();
            hud.Initialize(parentCanvas, font);
            return hud;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Initialize(Canvas parentCanvas, TMP_FontAsset font)
        {
            _canvas = parentCanvas;
            _font = font;
            if (_canvas == null) return;
            BuildCrosshair();
            BuildToast();
            BuildElevatorBar();
        }

        public void UpdateCrosshair(bool visible, bool targetingInspectable)
        {
            if (_crosshairRoot == null) return;
            if (_endingHudSuppressed) visible = false;
            if (_crosshairRoot.activeSelf != visible) _crosshairRoot.SetActive(visible);
            if (!visible) return;

            float targetSize = targetingInspectable ? 9f : 5.5f;
            _crosshairInner.sizeDelta = Vector2.Lerp(_crosshairInner.sizeDelta, new Vector2(targetSize, targetSize), Time.unscaledDeltaTime * 16f);
            _crosshairDot.color = targetingInspectable ? NotebookVisualSkin.Brass : new Color(0.95f, 0.93f, 0.87f, 0.88f);
            if (_crosshairRing != null)
            {
                Color rc = _crosshairRing.color;
                rc.a = Mathf.Lerp(rc.a, targetingInspectable ? 0.82f : 0.0f, Time.unscaledDeltaTime * 14f);
                _crosshairRing.color = rc;
            }
        }

        public void ShowToast(string eyebrow, string body, bool isDeduction = false)
        {
            if (_toastGroup == null || _endingHudSuppressed) return;
            Color accent = isDeduction ? new Color32(156, 218, 182, 255) : NotebookVisualSkin.Brass;
            // Limit queue depth so notifications never pile up endlessly
            if (_toastQueue.Count >= 2) _toastQueue.Dequeue();
            _toastQueue.Enqueue((eyebrow, body, accent));
            if (_toastCo == null)
            {
                _toastCo = StartCoroutine(ToastRoutine());
            }
        }

        public void ClearToastsImmediate()
        {
            _toastQueue.Clear();
            if (_toastCo != null)
            {
                StopCoroutine(_toastCo);
                _toastCo = null;
            }
            if (_toastGroup != null) _toastGroup.alpha = 0f;
        }

        public void UpdateElevatorBar(bool visible, int currentFloor, bool transitioning)
        {
            if (_elevatorBarRoot == null) return;
            if (_endingHudSuppressed) visible = false;
            if (_elevatorBarRoot.activeSelf != visible) _elevatorBarRoot.SetActive(visible);
            if (!visible) return;

            if (_elevatorStatusText != null)
            {
                _elevatorStatusText.text = transitioning
                    ? $"엘리베이터 이동 중   ·   현재 {currentFloor}F"
                    : $"엘리베이터   ·   현재 {currentFloor}F   (숫자키 1~4)";
            }

            for (int i = 0; i < 4; i++)
            {
                bool active = (i + 1) == currentFloor;
                if (_floorChipBg[i] != null)
                {
                    _floorChipBg[i].color = active ? NotebookVisualSkin.Brass : new Color32(42, 39, 36, 235);
                }
                if (_floorChipTxt[i] != null)
                {
                    _floorChipTxt[i].color = active ? NotebookVisualSkin.InkDark : NotebookVisualSkin.Ivory;
                }
            }
        }

        private IEnumerator ToastRoutine()
        {
            while (_toastQueue.Count > 0)
            {
                var item = _toastQueue.Dequeue();
                _toastEyebrow.text = item.eyebrow;
                _toastBody.text = item.body;
                _toastAccent.color = item.accent;

                float t = 0f;
                while (t < 0.22f)
                {
                    t += Time.unscaledDeltaTime;
                    _toastGroup.alpha = Mathf.Clamp01(t / 0.22f);
                    yield return null;
                }
                _toastGroup.alpha = 1f;

                yield return new WaitForSecondsRealtime(2.6f);

                t = 0f;
                while (t < 0.40f)
                {
                    t += Time.unscaledDeltaTime;
                    _toastGroup.alpha = 1f - Mathf.Clamp01(t / 0.40f);
                    yield return null;
                }
                _toastGroup.alpha = 0f;
            }
            _toastCo = null;
        }

        private void BuildCrosshair()
        {
            _crosshairRoot = new GameObject("CenterCrosshair", typeof(RectTransform));
            var rt = (RectTransform)_crosshairRoot.transform;
            rt.SetParent(_canvas.transform, false);
            rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(26f, 26f);

            // Subtle outer ring (visible on inspectable target)
            var ringGo = new GameObject("Ring", typeof(RectTransform), typeof(Image));
            var rrt = (RectTransform)ringGo.transform;
            rrt.SetParent(rt, false);
            rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(18f, 18f);
            rrt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _crosshairRing = ringGo.GetComponent<Image>();
            _crosshairRing.sprite = NotebookVisualSkin.SolidSprite;
            _crosshairRing.color = new Color(0.81f, 0.68f, 0.42f, 0f);
            _crosshairRing.raycastTarget = false;

            // Dark halo behind dot for visibility on bright surfaces
            var shadowGo = new GameObject("DotShadow", typeof(RectTransform), typeof(Image));
            var srt = (RectTransform)shadowGo.transform;
            srt.SetParent(rt, false);
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(9f, 9f);
            var shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.sprite = NotebookVisualSkin.SolidSprite;
            shadowImg.color = new Color(0.03f, 0.03f, 0.04f, 0.72f);
            shadowImg.raycastTarget = false;

            // Center dot
            var dotGo = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            _crosshairInner = (RectTransform)dotGo.transform;
            _crosshairInner.SetParent(rt, false);
            _crosshairInner.anchorMin = _crosshairInner.anchorMax = _crosshairInner.pivot = new Vector2(0.5f, 0.5f);
            _crosshairInner.sizeDelta = new Vector2(5.5f, 5.5f);
            _crosshairDot = dotGo.GetComponent<Image>();
            _crosshairDot.sprite = NotebookVisualSkin.SolidSprite;
            _crosshairDot.color = new Color(0.95f, 0.93f, 0.87f, 0.88f);
            _crosshairDot.raycastTarget = false;

            _crosshairRoot.SetActive(false);
        }

        private void BuildToast()
        {
            var go = new GameObject("HudNotificationToast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_canvas.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-36f, -32f);
            rt.sizeDelta = new Vector2(410f, 82f);

            var bg = go.GetComponent<Image>();
            bg.sprite = NotebookVisualSkin.SolidSprite;
            bg.color = new Color32(18, 17, 16, 228);
            bg.raycastTarget = false;

            _toastGroup = go.GetComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;

            // Right/left brass accent strip
            var accGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            var art = (RectTransform)accGo.transform;
            art.SetParent(rt, false);
            art.anchorMin = new Vector2(0f, 0f);
            art.anchorMax = new Vector2(0f, 1f);
            art.pivot = new Vector2(0f, 0.5f);
            art.sizeDelta = new Vector2(4f, 0f);
            _toastAccent = accGo.GetComponent<Image>();
            _toastAccent.sprite = NotebookVisualSkin.SolidSprite;
            _toastAccent.color = NotebookVisualSkin.Brass;
            _toastAccent.raycastTarget = false;

            _toastEyebrow = CreateLabel(rt, "Eyebrow", 18f, -12f, 376f, 22f, 14f, NotebookVisualSkin.Brass, FontStyles.Bold);
            _toastBody = CreateLabel(rt, "Body", 18f, -38f, 376f, 32f, 17.5f, NotebookVisualSkin.Ivory, FontStyles.Normal);
        }

        private void BuildElevatorBar()
        {
            _elevatorBarRoot = new GameObject("ElevatorHudBar", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)_elevatorBarRoot.transform;
            rt.SetParent(_canvas.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 22f); // Safely below HorrorSubtitleCanvas (y=96)
            rt.sizeDelta = new Vector2(510f, 56f);

            var bg = _elevatorBarRoot.GetComponent<Image>();
            bg.sprite = NotebookVisualSkin.SolidSprite;
            bg.color = new Color32(18, 17, 16, 228);
            bg.raycastTarget = false;

            // Top brass trim
            var trimGo = new GameObject("TopTrim", typeof(RectTransform), typeof(Image));
            var trt = (RectTransform)trimGo.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(0f, 2f);
            var timg = trimGo.GetComponent<Image>();
            timg.sprite = NotebookVisualSkin.SolidSprite;
            timg.color = NotebookVisualSkin.Brass;
            timg.raycastTarget = false;

            _elevatorStatusText = CreateLabel(rt, "Status", 20f, -10f, 310f, 36f, 16f, NotebookVisualSkin.Ivory, FontStyles.Normal);
            _elevatorStatusText.alignment = TextAlignmentOptions.MidlineLeft;

            for (int i = 0; i < 4; i++)
            {
                var chipGo = new GameObject($"FloorChip_{i + 1}", typeof(RectTransform), typeof(Image));
                var crt = (RectTransform)chipGo.transform;
                crt.SetParent(rt, false);
                crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(1f, 0.5f);
                crt.anchoredPosition = new Vector2(-16f - (3 - i) * 42f, 0f);
                crt.sizeDelta = new Vector2(36f, 34f);

                _floorChipBg[i] = chipGo.GetComponent<Image>();
                _floorChipBg[i].sprite = NotebookVisualSkin.SolidSprite;
                _floorChipBg[i].raycastTarget = false;

                var tgo = new GameObject("Num", typeof(RectTransform), typeof(TextMeshProUGUI));
                var lrt = (RectTransform)tgo.transform;
                lrt.SetParent(crt, false);
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                var tmp = tgo.GetComponent<TextMeshProUGUI>();
                if (_font != null) tmp.font = _font;
                tmp.text = $"{i + 1}F";
                tmp.fontSize = 15f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
                _floorChipTxt[i] = tmp;
            }

            _elevatorBarRoot.SetActive(false);
        }

        private TextMeshProUGUI CreateLabel(RectTransform parent, string name, float x, float y, float w, float h, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
