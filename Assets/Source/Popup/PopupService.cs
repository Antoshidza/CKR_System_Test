using R3;
using Source.App.Pooling;
using UnityEngine;

namespace Source.Popup
{
    public class PopupService : MonoBehaviour
    {
        [SerializeField] private PopupView _popupViewPrefab;
        [SerializeField] private Transform _root;
        
        private MonoPool<PopupView> _popupViewPool;

        private void Awake() => 
            _popupViewPool = new MonoPool<PopupView>(() => 
            {
                var popUp = Instantiate(_popupViewPrefab, _root);
                popUp.Closed
                    .Subscribe(_ => _popupViewPool.Release(popUp))
                    .AddTo(this);
                return popUp;
            },
            popup => 
            {
                popup.transform.SetParent(_root);
                popup.transform.localScale = Vector3.one;
                popup.transform.localPosition = new  Vector3(popup.transform.localPosition.x, popup.transform.localPosition.y, 0f);
            });

        public void ShowPopup(string title, string description)
        {
            var popup = _popupViewPool.Get();
            popup.TitleLabel.text = title;
            popup.DescriptionLabel.text = description;
        }
    }
}