using R3;

namespace Source.Common.Presentation
{
    public abstract class APresenter
    {
        private readonly Subject<bool> _activeStateChanged = new ();
        
        public bool IsActive { get; private set; }
        public Observable<bool> ActiveStateChanged => _activeStateChanged;

        public void SetActive(bool isActive)
        {
            IsActive = isActive;
            OnActiveStateChanged();
            _activeStateChanged.OnNext(isActive);
        }

        protected virtual void OnActiveStateChanged() { }
    }
}