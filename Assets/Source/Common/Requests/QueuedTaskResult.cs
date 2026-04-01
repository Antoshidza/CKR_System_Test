namespace Source.Common.Requests
{
    public enum QueuedTaskResult : byte
    {
        Succeeded,
        Canceled,
        Removed,
    }
}
