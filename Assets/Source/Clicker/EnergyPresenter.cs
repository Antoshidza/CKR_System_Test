using System;
using System.Globalization;
using R3;
using Source.Common.Presentation;
using TMPro;

namespace Source.Clicker
{
    public class EnergyPresenter : APresenter, IDisposable
    {
        private readonly Energy _energy;
        private readonly TMP_Text _label;
        private readonly IDisposable _sub;

        public EnergyPresenter(Energy energy, TMP_Text label)
        {
            _energy = energy;
            _label = label;
            _sub = energy.Current.Merge(energy.Max)
                .Where(_ => IsActive)
                .Subscribe(_ => UpdateLabel());
        }

        protected override void OnActiveStateChanged() => 
            UpdateLabel();

        public void UpdateLabel() => 
            _label.text = 
                $"ENERGY:\n{_energy.Current.CurrentValue.ToString("0.#", CultureInfo.InvariantCulture)} / {_energy.Max.CurrentValue.ToString("0.#", CultureInfo.InvariantCulture)}";

        public void Dispose() =>
            _sub.Dispose();
    }
}
