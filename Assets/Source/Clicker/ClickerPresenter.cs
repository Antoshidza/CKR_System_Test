using System;
using R3;
using Source.App.Pooling;
using Source.Common.Presentation;
using Source.Common.Ui;
using Source.Tabs;
using UnityEngine;

namespace Source.Clicker
{
    public class ClickerPresenter : APresenter, IDisposable
    {
        private readonly Earn _earn;
        private readonly ClickerView _clickerView;
        private readonly IDisposable _sub;

        public ClickerPresenter(Gold gold, Energy energy, Earn earn, Tabs.Tabs tabs, ClickerView clickerView, UiFlyCanvas uiFlyCanvas)
        {
            _earn = earn;
            _clickerView = clickerView;

            var goldPresenter = new GoldPresenter(gold, clickerView.GoldLabel);
            var energyPresenter = new EnergyPresenter(energy, clickerView.EnergyLabel);

            var earnEnoughEnergySub = earn.CanPerform.Subscribe(_ => UpdateCanPerform());
            var earnBtnSub = clickerView.EarnButtonView.Button.OnClickAsObservable().Subscribe(_ => earn.TryPerform());
            var coinsPool = new MonoPool<RectTransform>(clickerView.CoinFlyPrefab);
            var coinFly = new UiFly.Runner(
                uiFlyCanvas.Canvas,
                UiFly.Point.From((RectTransform)clickerView.EarnButtonView.Button.transform),
                UiFly.Point.From(clickerView.GoldLabel.rectTransform),
                coin => coinsPool.Release(coin));
            var earnPerformedSub = earn.Performed
                .Where(_ => IsActive)
                .Subscribe(_ =>
                {
                    clickerView.EarnButtonView.PerformPressFeedback();
                    coinFly.Do(coinsPool.Get());
                });

            var selfActiveSub = ActiveStateChanged
                .Subscribe(isActive => 
                {
                    clickerView.gameObject.SetActive(isActive);
                    uiFlyCanvas.gameObject.SetActive(isActive);
                    goldPresenter.SetActive(isActive);
                    energyPresenter.SetActive(isActive);
                }); 
            
            var tabsSub = tabs.Subscribe(tabKind => SetActive(tabKind == ETabs.Clicker));

            _sub = Disposable.Combine(
                goldPresenter,
                energyPresenter,
                earnEnoughEnergySub,
                earnBtnSub,
                earnPerformedSub,
                selfActiveSub,
                tabsSub
            );
        }

        private void UpdateCanPerform() => 
            _clickerView.EarnButtonView.Interactable = _earn.CanPerform.CurrentValue;

        public void Dispose() =>
            _sub.Dispose();
    }
}
