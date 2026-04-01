using System;
using System.Collections.Generic;
using R3;

namespace Source.Common.EventChannel
{
    public class EventChannel : IEventChannel
    {
        private readonly Dictionary<Type, object> _observablesMap = new();
        
        public Observable<TEvent> GetEventObservable<TEvent>()
        {
            var observableType = typeof(TEvent);
            if (!_observablesMap.TryGetValue(observableType, out var observable))
            {
                observable = new Subject<TEvent>();
                _observablesMap[observableType] = observable;
            }

            return observable as Observable<TEvent>;
        }

        public bool HasObservable<TEvent>() => 
            _observablesMap.ContainsKey(typeof(TEvent));

        public void Dispatch<TEvent>(TEvent eventData)
        {
            if(!_observablesMap.TryGetValue(typeof(TEvent), out var subject)) return;
            (subject as Subject<TEvent>)!.OnNext(eventData);
        }
    }
}