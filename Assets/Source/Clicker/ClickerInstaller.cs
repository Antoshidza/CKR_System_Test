using UnityEngine;
using Zenject;

namespace Source.Clicker
{
    public class ClickerInstaller : MonoInstaller
    {
        [SerializeField] private Config _config;

        public override void InstallBindings()
        {
            Container.BindInstance(new Gold(_config.InitialGold));
            Container.BindInstance(new Energy(_config.InitialEnergy, _config.MaxEnergy));

            Container.Bind<Earn>()
                .AsSingle()
                .WithArguments(_config.GoldGainPerEarn, _config.EnergyWastePerEarn);

            Container.BindInterfacesAndSelfTo<EnergyAutoRecovery>()
                .AsSingle()
                .WithArguments(_config.EnergyAutoRecoveryInterval, _config.EnergyAutoRecoveryAmount)
                .NonLazy();

            Container.BindInterfacesAndSelfTo<AutoEarn>()
                .AsSingle()
                .WithArguments(_config.AutoEarnInterval)
                .NonLazy();

            Container.BindInterfacesAndSelfTo<ClickerPresenter>()
                .AsSingle()
                .NonLazy();
        }
    }
}
