using UnityEngine;
using Zenject;

namespace Source.Dogs
{
    public class DogsInstaller : MonoInstaller
    {
        [SerializeField] private Config _config;
        
        public override void InstallBindings()
        {
            Container.Bind<DogsPresenter>()
                .AsSingle()
                .WithArguments(_config.BreedCount)
                .NonLazy();
        }
    }
}