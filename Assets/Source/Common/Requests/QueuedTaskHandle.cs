using Cysharp.Threading.Tasks;

namespace Source.Common.Requests
{
    public readonly struct QueuedTaskHandle
    {
        internal QueuedTaskHandle(int id, UniTask<QueuedTaskResult> task)
        {
            Id = id;
            Task = task;
        }

        internal int Id { get; }
        public UniTask<QueuedTaskResult> Task { get; }
        public bool IsValid => Id != 0;
    }
}
