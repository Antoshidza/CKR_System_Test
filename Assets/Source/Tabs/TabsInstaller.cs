using Zenject;

namespace Source.Tabs
{
    public class TabsInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInstance(new Tabs(ETabs.Clicker));
            
            Container.Bind<TabsPresenter>()
                .AsSingle()
                .NonLazy();
        }
    }
}