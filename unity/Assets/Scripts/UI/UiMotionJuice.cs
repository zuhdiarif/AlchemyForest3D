using AlchemyForest.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlchemyForest.UI
{
    public sealed class UiPanelPopIn : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private bool _playing;

        private void OnEnable()
        {
            if (_cg == null)
            {
                _cg = GetComponent<CanvasGroup>();
                if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
            }
            if (!Application.isPlaying)
            {
                _cg.alpha = 1.0f;
                transform.localScale = Vector3.one;
                _playing = false;
                return;
            }
            _elapsed = 0.0f;
            _playing = true;
            _cg.alpha = 0.0f;
            transform.localScale = Vector3.one * 0.93f;
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / 0.20f);
            float e = Ease.OutBack(t);
            if (_cg != null) _cg.alpha = Ease.OutCubic(t);
            transform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.93f, Vector3.one, e);
            if (t >= 1.0f)
            {
                if (_cg != null) _cg.alpha = 1.0f;
                transform.localScale = Vector3.one;
                _playing = false;
            }
        }
    }

    public sealed class UiButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float HoverScale = 1.045f;
        public float PressScale = 0.96f;

        private Vector3 _targetScale = Vector3.one;
        private bool _hovered;
        private bool _pressed;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            RefreshTarget();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            RefreshTarget();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            RefreshTarget();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            RefreshTarget();
        }

        private void RefreshTarget()
        {
            float s = _pressed ? PressScale : (_hovered ? HoverScale : 1.0f);
            _targetScale = Vector3.one * s;
        }

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            _targetScale = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float t = 1.0f - Mathf.Exp(-16.0f * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, t);
        }
    }

    public sealed class UiSlowSpin : MonoBehaviour
    {
        public float DegreesPerSecond = 14.0f;

        private void Update()
        {
            transform.Rotate(0.0f, 0.0f, DegreesPerSecond * Time.unscaledDeltaTime);
        }
    }

    public sealed class UiSparkleDrift : MonoBehaviour
    {
        public float Speed = 2.4f;
        public float PhaseOffset;
        public float BobAmplitude = 6.0f;

        private RectTransform _rt;
        private UnityEngine.UI.Image _img;
        private Vector2 _basePos;
        private bool _initialized;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _img = GetComponent<UnityEngine.UI.Image>();
        }

        private void Start()
        {
            if (_rt != null)
            {
                _basePos = _rt.anchoredPosition;
                _initialized = true;
            }
        }

        private void Update()
        {
            if (!_initialized || _rt == null) return;
            float t = Time.unscaledTime * Speed + PhaseOffset;
            float pulse = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * 1.4f));
            _rt.anchoredPosition = _basePos + new Vector2(Mathf.Cos(t * 0.7f) * 3.0f, Mathf.Sin(t) * BobAmplitude);
            _rt.localScale = Vector3.one * (0.65f + 0.45f * pulse);
            if (_img != null)
            {
                Color c = _img.color;
                c.a = pulse * 0.85f;
                _img.color = c;
            }
        }
    }
}
