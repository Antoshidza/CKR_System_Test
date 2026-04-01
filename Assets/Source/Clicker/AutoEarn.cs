using System;
using R3;
using Source.Common.Time;

namespace Source.Clicker
{
    public class AutoEarn : IDisposable
    {
        private readonly IDisposable _sub;

        public AutoEarn(Earn earn, float interval)
        {
            if (interval <= 0f)
                throw new ArgumentOutOfRangeException(nameof(interval), interval, "Interval must be greater than zero.");

            _sub = new Interval(interval).Completed
                .Subscribe(count =>
                {
                    if (!earn.CanPerform.CurrentValue) return;
                    for (int i = 0; i < count; i++)
                        earn.TryPerform();
                });
        }

        public void Dispose() =>
            _sub.Dispose();
    }
}