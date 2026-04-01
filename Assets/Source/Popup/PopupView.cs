using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Popup
{
    public class PopupView : MonoBehaviour
    {
        [field: SerializeField] public TMP_Text TitleLabel { get; private set; }
        [field: SerializeField] public TMP_Text DescriptionLabel { get; private set; }
        [SerializeField] private Button _closeButton;

        public Observable<Unit> Closed => _closeButton.OnClickAsObservable();
    }
}