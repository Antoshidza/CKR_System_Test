using System;
using R3;
using Source.Common.Time;

namespace Source.Clicker
{
    public class EnergyAutoRecovery : IDisposable
    {
        private readonly IDisposable _sub;

        public EnergyAutoRecovery(Energy energy, float interval, double recovery)
        {
            if (interval <= 0f)
                throw new ArgumentOutOfRangeException(nameof(interval), interval, "Interval must be greater than zero.");

            _sub = new Interval(interval).Completed
                .Subscribe(count => energy.Change(recovery * count));
        }

        public void Dispose() =>
            _sub.Dispose();
    }
}
