using System;
using R3;
using Source.Common.Optional;
using UnityEngine;

namespace Source.Common.Time
{
    public class Interval : IDisposable
    {
        private readonly IDisposable _sub;
        private readonly float _interval;
        private readonly Subject<int> _completed = new();
        private float _timer;

        public bool Paused;
        public Observable<int> Completed => _completed; 

        public Interval(float interval, Option<float> initialTimer = default)
        {
            _interval = interval;
            
            if(initialTimer.IsSome)
                _timer = initialTimer.Value;
            else
                Reset();

            _sub = Observable.EveryUpdate()
                .Where(_ => !Paused)
                .Subscribe(_ => 
                {
                    _timer -= UnityEngine.Time.deltaTime;
                    if (_timer > 0f)
                        return;

                    var intervalsElapsed = Mathf.FloorToInt(-_timer / interval) + 1;
                    _completed.OnNext(intervalsElapsed);
                    _timer += interval * intervalsElapsed;
                });
        }

        public void Reset() => 
            _timer = _interval;
        
        public void SetTimer(float value) =>
            _timer = value;

        public void Dispose() => 
            _sub.Dispose();
    }
}