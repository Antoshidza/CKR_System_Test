using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Source.Common.Requests
{
    public sealed class TaskQueue : IDisposable
    {
        private const int None = -1;

        private readonly List<Entry> _entries = new();
        private readonly Stack<int> _freeSlots = new();
        private readonly Dictionary<int, int> _idToSlot = new();
        private readonly CancellationTokenSource _disposeCts = new();

        private int _pendingHead = None;
        private int _pendingTail = None;
        private int _nextId = 1;
        private bool _isProcessing;
        private bool _isDisposed;

        public QueuedTaskHandle Enqueue(Func<CancellationToken, UniTask> process, CancellationToken cancellationToken = default)
        {
            if (process == null) throw new ArgumentNullException(nameof(process));

            var completion = AutoResetUniTaskCompletionSource<QueuedTaskResult>.Create();
            var itemId = NextId();
            var slot = AllocateSlot();
            _entries[slot] = new Entry
            {
                Id = itemId,
                State = EntryState.Pending,
                Process = process,
                Completion = completion,
                ExternalCancellationToken = cancellationToken,
                PendingNext = None,
                PendingPrev = None,
            };

            _idToSlot[itemId] = slot;
            EnqueuePending(slot);
            EnsureProcessor();

            return new QueuedTaskHandle(itemId, completion.Task);
        }

        public bool Cancel(QueuedTaskHandle handle) =>
            TryCancel(handle.Id);

        public bool Remove(QueuedTaskHandle handle) =>
            TryRemove(handle.Id);

        public void Dispose()
        {
            if (_isDisposed) return;

            _isDisposed = true;
            _disposeCts.Cancel();

            var ids = new int[_idToSlot.Count];
            _idToSlot.Keys.CopyTo(ids, 0);

            foreach (var id in ids) 
                TryCancel(id);

            _disposeCts.Dispose();
        }

        private void EnsureProcessor()
        {
            if (_isProcessing)
                return;

            _isProcessing = true;
            RunProcessorAsync().Forget();
        }

        private bool TryCancel(int id)
        {
            if (id == 0 || !_idToSlot.TryGetValue(id, out var slot))
                return false;

            var entry = _entries[slot];
            if (entry.State == EntryState.Completed || entry.State == EntryState.Free)
                return false;

            if (entry.State == EntryState.Pending)
            {
                RemovePending(slot);
                CompleteAsCanceled(slot);
                return true;
            }

            entry.ExecutionCancellation?.Cancel();
            return true;
        }

        private bool TryRemove(int id)
        {
            if (id == 0 || !_idToSlot.TryGetValue(id, out var slot))
                return false;

            var entry = _entries[slot];
            if (entry.State != EntryState.Pending)
                return false;

            RemovePending(slot);
            CompleteAsRemoved(slot);
            return true;
        }

        private async UniTaskVoid RunProcessorAsync()
        {
            while (true)
            {
                if (!TryDequeuePending(out var slot))
                {
                    _isProcessing = false;
                    return;
                }

                var entry = _entries[slot];
                if (entry.State != EntryState.Pending)
                    continue;

                if (_isDisposed || entry.ExternalCancellationToken.IsCancellationRequested)
                {
                    CompleteAsCanceled(slot);
                    continue;
                }

                var executionCts = CreateExecutionCancellationSource(entry.ExternalCancellationToken);
                entry.State = EntryState.Running;
                entry.ExecutionCancellation = executionCts;
                _entries[slot] = entry;

                try
                {
                    await entry.Process(executionCts.Token);

                    if (executionCts.IsCancellationRequested)
                        CompleteAsCanceled(slot);
                    else
                        CompleteAsSucceeded(slot);
                }
                catch (OperationCanceledException)
                {
                    CompleteAsCanceled(slot);
                }
                catch (Exception ex)
                {
                    CompleteAsFaulted(slot, ex);
                }
            }
        }

        private void CompleteAsSucceeded(int slot)
        {
            if (!TryBeginCompletion(slot, out var entry))
                return;

            entry.Completion.TrySetResult(QueuedTaskResult.Succeeded);
            ReleaseSlot(slot, entry);
        }

        private void CompleteAsCanceled(int slot)
        {
            if (!TryBeginCompletion(slot, out var entry))
                return;

            entry.Completion.TrySetResult(QueuedTaskResult.Canceled);
            ReleaseSlot(slot, entry);
        }

        private void CompleteAsRemoved(int slot)
        {
            if (!TryBeginCompletion(slot, out var entry))
                return;

            entry.Completion.TrySetResult(QueuedTaskResult.Removed);
            ReleaseSlot(slot, entry);
        }

        private void CompleteAsFaulted(int slot, Exception exception)
        {
            if (!TryBeginCompletion(slot, out var entry))
                return;

            entry.Completion.TrySetException(exception);
            ReleaseSlot(slot, entry);
        }

        private bool TryBeginCompletion(int slot, out Entry entry)
        {
            entry = _entries[slot];
            if (entry.State is EntryState.Completed or EntryState.Free)
                return false;

            entry.State = EntryState.Completed;
            _entries[slot] = entry;
            _idToSlot.Remove(entry.Id);
            return true;
        }

        private void ReleaseSlot(int slot, Entry entry)
        {
            entry.ExecutionCancellation?.Dispose();
            entry.ExecutionCancellation = null;
            entry.Process = null;
            entry.Completion = null;
            entry.PendingNext = None;
            entry.PendingPrev = None;
            entry.ExternalCancellationToken = CancellationToken.None;
            entry.Id = 0;
            entry.State = EntryState.Free;
            _entries[slot] = entry;
            _freeSlots.Push(slot);
        }

        private int AllocateSlot()
        {
            if (_freeSlots.Count > 0)
                return _freeSlots.Pop();

            var slot = _entries.Count;
            _entries.Add(default);
            return slot;
        }

        private void EnqueuePending(int slot)
        {
            var entry = _entries[slot];
            entry.PendingPrev = _pendingTail;
            entry.PendingNext = None;
            _entries[slot] = entry;

            if (_pendingTail != None)
            {
                var tailEntry = _entries[_pendingTail];
                tailEntry.PendingNext = slot;
                _entries[_pendingTail] = tailEntry;
            }
            else
                _pendingHead = slot;

            _pendingTail = slot;
        }

        private bool TryDequeuePending(out int slot)
        {
            slot = _pendingHead;
            if (slot == None)
            {
                return false;
            }

            RemovePending(slot);
            return true;
        }

        private void RemovePending(int slot)
        {
            var entry = _entries[slot];
            var prev = entry.PendingPrev;
            var next = entry.PendingNext;

            if (prev != None)
            {
                var prevEntry = _entries[prev];
                prevEntry.PendingNext = next;
                _entries[prev] = prevEntry;
            }
            else
                _pendingHead = next;

            if (next != None)
            {
                var nextEntry = _entries[next];
                nextEntry.PendingPrev = prev;
                _entries[next] = nextEntry;
            }
            else
                _pendingTail = prev;

            entry.PendingPrev = None;
            entry.PendingNext = None;
            _entries[slot] = entry;
        }

        private int NextId() => 
            _nextId++;

        private CancellationTokenSource CreateExecutionCancellationSource(CancellationToken cancellationToken) =>
            cancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(_disposeCts.Token, cancellationToken)
                : CancellationTokenSource.CreateLinkedTokenSource(_disposeCts.Token);

        private enum EntryState : byte
        {
            Free,
            Pending,
            Running,
            Completed,
        }

        private struct Entry
        {
            public int Id;
            public int PendingPrev;
            public int PendingNext;
            public EntryState State;
            public Func<CancellationToken, UniTask> Process;
            public AutoResetUniTaskCompletionSource<QueuedTaskResult> Completion;
            public CancellationToken ExternalCancellationToken;
            public CancellationTokenSource ExecutionCancellation;
        }
    }
}
