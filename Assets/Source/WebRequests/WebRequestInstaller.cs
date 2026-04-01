using Source.Common.Requests;
using Zenject;

namespace Source.WebRequests
{
    public class WebRequestInstaller : MonoInstaller
    {
        public const string WebRequestTaskQueueId = "WebRequestTaskQueue";
        
        public override void InstallBindings() =>
            Container.Bind<TaskQueue>()
                .WithId(WebRequestTaskQueueId)
                .AsSingle()
                .NonLazy();
    }
}