using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Source.Tabs
{
    public class Tab : MonoBehaviour,
        IPointerClickHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler,
        ISubmitHandler
    {
        [SerializeField] private Graphic _targetGraphic;
        [SerializeField] private ColorBlock _colors = ColorBlock.defaultColorBlock;
        [SerializeField] private bool _interactable = true;
        [field: SerializeField] public ETabs Kind { get; private set; }

        private readonly Subject<bool> _onValueChanged = new();

        private bool _isOn;
        private bool _isPointerInside;
        private bool _isPointerDown;
        private bool _isSelected;

        public Observable<bool> OnValueChanged => _onValueChanged;
        public bool IsOn => _isOn;
        public bool Interactable
        {
            get => _interactable;
            set
            {
                if (_interactable == value)
                    return;

                _interactable = value;
                ApplyStyle(true);
            }
        }

        private void Awake()
        {
            if (!_targetGraphic)
                _targetGraphic = GetComponent<Graphic>();
        }

        private void OnEnable() =>
            ApplyStyle(true);

        public void Activate(bool notify = true) =>
            SetValue(true, notify);

        public void SetValue(bool isActive, bool notify = true)
        {
            if (_isOn == isActive)
            {
                ApplyStyle(true);
                return;
            }

            _isOn = isActive;
            ApplyStyle(true);

            if (notify)
                _onValueChanged.OnNext(isActive);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!CanInteract())
                return;

            SetValue(true);
            EventSystem.current?.SetSelectedGameObject(gameObject, eventData);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isPointerInside = true;
            ApplyStyle(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPointerInside = false;
            _isPointerDown = false;
            ApplyStyle(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanInteract())
                return;

            _isPointerDown = true;
            ApplyStyle(false);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPointerDown = false;
            ApplyStyle(false);
        }

        public void OnSelect(BaseEventData eventData)
        {
            _isSelected = true;
            ApplyStyle(false);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            _isPointerDown = false;
            ApplyStyle(false);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!CanInteract())
                return;

            SetValue(true);
            EventSystem.current?.SetSelectedGameObject(gameObject, eventData);
        }

        private bool CanInteract() =>
            isActiveAndEnabled && _interactable;

        private void ApplyStyle(bool instant)
        {
            if (!_targetGraphic)
                return;

            var color = EvaluateColor();
            if (instant)
                _targetGraphic.canvasRenderer.SetColor(color);
            else
                _targetGraphic.CrossFadeColor(color, _colors.fadeDuration, true, true);
        }

        private Color EvaluateColor()
        {
            if (!_interactable)
                return _colors.disabledColor;

            if (_isPointerDown)
                return _colors.pressedColor;

            if (_isOn)
                return _colors.selectedColor;

            if (_isPointerInside || _isSelected)
                return _colors.highlightedColor;

            return _colors.normalColor;
        }
    }
}
