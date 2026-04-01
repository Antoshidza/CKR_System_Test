using Source.Common.Optional;
using Source.Common.Time;
using UnityEngine;
using Zenject;

namespace Source.Weather
{
    public class WeatherInstaller : MonoInstaller
    {
        public const string WeatherRequestIntervalId = "WeatherRequestInterval";

        [SerializeField] private Config _config;
        
        public override void InstallBindings()
        {
            Container.Bind<Interval>()
                .WithId(WeatherRequestIntervalId)
                .FromInstance(new Interval(_config.RequestInterval, Option<float>.Some(0f)))
                .AsSingle();

            Container.Bind<WeatherPresenter>()
                .AsSingle()
                .NonLazy();
        }
    }
}
