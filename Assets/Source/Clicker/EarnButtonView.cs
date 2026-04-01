using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Source.Clicker
{
    public class EarnButtonView : MonoBehaviour
    {
        private static readonly Vector3 PressedScale = new(0.92f, 0.92f, 1f);

        [field: SerializeField] public Button Button { get; private set; }
        [SerializeField] private Image _image;
        [SerializeField] private Color _disabledColor = new(0.45f, 0.45f, 0.45f, 0.8f);
        [SerializeField] private Vector3 _disabledScale = new(0.98f, 0.98f, 1f);
        [SerializeField] private UnityEvent _pressFeedbackPerformed;

        private Vector3 _defaultScale;
        private Color _defaultColor;
        private Sequence _pressFeedbackSequence;
        private bool _isInteractable;
        private bool _hasPendingInteractable;
        private bool _pendingInteractable;
        private bool _isInitialized;

        public bool Interactable
        {
            get => _isInteractable;
            set
            {
                if (_pressFeedbackSequence != null && _pressFeedbackSequence.IsActive() && _pressFeedbackSequence.IsPlaying() && !value)
                {
                    _hasPendingInteractable = true;
                    _pendingInteractable = false;
                    return;
                }

                ApplyInteractableState(value);
            }
        }

        public void PerformPressFeedback()
        {
            LazyInitialized();

            var buttonTransform = Button.transform;
            var pressedColor = _defaultColor * 0.85f;
            pressedColor.a = _defaultColor.a;

            _pressFeedbackSequence?.Kill();
            buttonTransform.DOKill();
            _image.DOKill();

            buttonTransform.localScale = _defaultScale;
            _image.color = _defaultColor;

            _pressFeedbackSequence = DOTween.Sequence()
                .Append(buttonTransform.DOScale(PressedScale, 0.07f).SetEase(Ease.OutQuad))
                .Join(_image.DOColor(pressedColor, 0.07f))
                .Append(buttonTransform.DOScale(_defaultScale, 0.12f).SetEase(Ease.OutBack))
                .Join(_image.DOColor(_defaultColor, 0.12f))
                .OnComplete(ApplyPendingOrCurrentState)
                .OnKill(ApplyCurrentVisualState);
            
            _pressFeedbackPerformed.Invoke();
        }

        private void ApplyPendingOrCurrentState()
        {
            if (_hasPendingInteractable)
            {
                var interactable = _pendingInteractable;
                _hasPendingInteractable = false;
                ApplyInteractableState(interactable);
                return;
            }

            ApplyCurrentVisualState();
        }

        private void ApplyInteractableState(bool interactable)
        {
            LazyInitialized();
            
            _isInteractable = interactable;
            Button.interactable = interactable;
            _hasPendingInteractable = false;
            ApplyCurrentVisualState();
        }

        private void LazyInitialized()
        {
            if (_isInitialized)
                return;

            Button.transition = Selectable.Transition.None;
            _defaultScale = Button.transform.localScale;
            _defaultColor = _image.color;
            _isInitialized = true;
        }

        private void ApplyCurrentVisualState()
        {
            var targetScale = _isInteractable ? _defaultScale : _disabledScale;
            var targetColor = _isInteractable ? _defaultColor : _disabledColor;

            Button.transform.localScale = targetScale;
            _image.color = targetColor;
        }
    }
}
