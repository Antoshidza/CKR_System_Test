using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Dogs
{
    public class DogTitleView : MonoBehaviour
    {
        [field: SerializeField] public TMP_Text NumberLabel { get; private set; }
        [field: SerializeField] public TMP_Text NameLabel { get; private set; }
        [SerializeField] private GameObject _loadingIcon;
        [SerializeField] private Button _button;
        
        public Observable<Unit> Clicked => _button.OnClickAsObservable();
        public bool IsLoading { set =>  _loadingIcon.SetActive(value); }
    }
}