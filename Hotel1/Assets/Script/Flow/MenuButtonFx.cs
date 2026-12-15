using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hotel1.Flow
{
    /// <summary>
    /// Smooth hover/selection feedback (brass accent bar, gentle slide, soft audio cue) for menu buttons.
    /// </summary>
    public sealed class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler
    {
        private Image _background;
        private Image _accentBar;
        private TextMeshProUGUI _label;
        private RectTransform _labelRect;
        private Color _normalBg;
        private Color _hoverBg;
        private Color _normalText;
        private Color _hoverText;
        private float _baseLabelX;
        private float _slideDistance;
        private bool _hovered;
        private float _blend;

        public void Configure(
            Image background,
            Image accentBar,
            TextMeshProUGUI label,
            Color normalBg,
            Color hoverBg,
            Color normalText,
            Color hoverText,
            float slideDistance = 10f)
        {
            _background = background;
            _accentBar = accentBar;
            _label = label;
            _labelRect = label != null ? label.rectTransform : null;
            _normalBg = normalBg;
            _hoverBg = hoverBg;
            _normalText = normalText;
            _hoverText = hoverText;
            _slideDistance = slideDistance;
            if (_labelRect != null)
            {
                _baseLabelX = _labelRect.anchoredPosition.x;
            }
            ApplyVisual(0f);
        }

        private void OnDisable()
        {
            _hovered = false;
            _blend = 0f;
            ApplyVisual(0f);
        }

        private void Update()
        {
            float target = _hovered ? 1f : 0f;
            if (Mathf.Approximately(_blend, target)) return;
            _blend = Mathf.MoveTowards(_blend, target, Time.unscaledDeltaTime * 9f);
            ApplyVisual(_blend);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            _hovered = true;
            GameAudioRouter.PlayUiHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!IsInteractable()) return;
            _hovered = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _hovered = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            GameAudioRouter.PlayUiClick();
        }

        private bool IsInteractable()
        {
            Button btn = GetComponent<Button>();
            return btn == null || btn.interactable;
        }

        private void ApplyVisual(float t)
        {
            if (_background != null)
            {
                _background.color = Color.Lerp(_normalBg, _hoverBg, t);
            }
            if (_label != null)
            {
                _label.color = Color.Lerp(_normalText, _hoverText, t);
            }
            if (_accentBar != null)
            {
                Color c = _accentBar.color;
                c.a = Mathf.Lerp(0.18f, 1f, t);
                _accentBar.color = c;
            }
            if (_labelRect != null)
            {
                Vector2 p = _labelRect.anchoredPosition;
                p.x = _baseLabelX + _slideDistance * t;
                _labelRect.anchoredPosition = p;
            }
        }
    }
}
