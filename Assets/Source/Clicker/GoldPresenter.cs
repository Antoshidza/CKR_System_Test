using System;
using System.Globalization;
using R3;
using Source.Common.Presentation;
using TMPro;

namespace Source.Clicker
{
    public class GoldPresenter : APresenter, IDisposable
    {
        private readonly Gold _gold;
        private readonly TMP_Text _label;

        private readonly IDisposable _sub;

        public GoldPresenter(Gold gold, TMP_Text label)
        {
            _gold = gold;
            _label = label;
            _sub = gold
                .Where(_ => IsActive)
                .Subscribe(UpdateValue);
        }

        protected override void OnActiveStateChanged() => 
            UpdateValue(_gold.CurrentValue);

        private void UpdateValue(double value) => 
            _label.text = $"GOLD:\n{value.ToString("0.#", CultureInfo.InvariantCulture)}";

        public void Dispose() =>
            _sub.Dispose();
    }
}
