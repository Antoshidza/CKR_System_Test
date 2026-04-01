using R3;
using Source.App.Pooling;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Dogs
{
    public class DogsView : MonoBehaviour
    {
        [field: SerializeField] public DogTitleView DogTitlePrefab { get; private set; }
        [field: SerializeField] public RectTransform Root { get; private set; }
        [SerializeField] private GameObject _loadingIcon;

        private MonoPool<DogTitleView> _titleViewPool;
        private bool _hasNewTitles;
        private readonly Subject<DogTitleView> _titleClicked = new();

        public bool IsLoading { set => _loadingIcon.SetActive(value); }
        public Observable<DogTitleView> TitleClicked => _titleClicked;

        private void Update()
        {
            if(!_hasNewTitles) return;
            _hasNewTitles = false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(Root );
        }

        private void Awake() => 
            _titleViewPool = new(
            () =>
            {
                var title = Instantiate(DogTitlePrefab, Root);
                title.Clicked.Subscribe(_ => _titleClicked.OnNext(title)).AddTo(this);
                return title;
            },
            title =>
            {
                if(title.transform.parent != Root)
                {
                    var trs = title.transform; 
                    trs.SetParent(Root);
                    var localPos = trs.localPosition;
                    trs.localPosition = new Vector3(localPos.x, localPos.y, 0f);
                }
            });

        public DogTitleView DisplayTitleView()
        {
            _hasNewTitles = true;
            
            var view = _titleViewPool.Get();
            view.transform.SetParent(Root);
            view.transform.localScale = Vector3.one;
            return view;
        }

        public void Hide(DogTitleView titleView) => 
            _titleViewPool.Release(titleView);
    }
}