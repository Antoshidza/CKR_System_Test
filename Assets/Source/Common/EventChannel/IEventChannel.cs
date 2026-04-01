using R3;

namespace Source.Common.EventChannel
{
    public interface IEventChannel
    {
        public Observable<TEvent> GetEventObservable<TEvent>();
        public bool HasObservable<TEven>();
        public void Dispatch<TEvent>(TEvent eventData);
    }
}