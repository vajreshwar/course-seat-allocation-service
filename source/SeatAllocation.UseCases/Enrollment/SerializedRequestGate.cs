namespace CourseWaitlist.Application.Enrollment;

/// <summary>
/// An asynchronous mutual-exclusion gate that gives the lock to callers strictly in the order they asked for it
/// (02-application section 6, A-6). <see cref="SemaphoreSlim"/> does not document first-come-first-served release, so the
/// waitlist's first-in, first-out promise would otherwise rest on an implementation detail.
/// </summary>
/// <remarks>
/// Thread-safe. A caller that cannot get the lock joins a queue inside <see cref="WaitAsync"/> before its first
/// <c>await</c>, so the order of calls is the order of the queue. <see cref="Release"/> passes ownership straight to the
/// longest-waiting caller and never leaves the lock free in between, so a late arrival cannot overtake the queue.
/// </remarks>
internal sealed class FifoGate
{
    private readonly object _sync = new();
    private readonly LinkedList<TaskCompletionSource> _waiters = new();
    private bool _held;

    /// <summary>
    /// Waits for the lock. When the lock is free it is taken at once; otherwise the caller queues behind everyone already waiting.
    /// </summary>
    /// <param name="ct">Cancels the wait. A cancelled caller leaves the queue and never owns the lock.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled before the lock was handed over.</exception>
    public async Task WaitAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        TaskCompletionSource waiter;
        LinkedListNode<TaskCompletionSource> node;
        lock (_sync)
        {
            if (!_held)
            {
                _held = true;
                return;
            }

            waiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            node = _waiters.AddLast(waiter);
        }

        using var registration = ct.Register(
            static state =>
            {
                var (gate, queued, token) = ((FifoGate, LinkedListNode<TaskCompletionSource>, CancellationToken))state!;
                gate.Cancel(queued, token);
            },
            (this, node, ct));

        await waiter.Task.ConfigureAwait(false);
    }

    /// <summary>Gives the lock to the longest-waiting caller, or frees it when nobody is waiting.</summary>
    /// <exception cref="InvalidOperationException">The lock is not held.</exception>
    public void Release()
    {
        TaskCompletionSource? next = null;
        lock (_sync)
        {
            if (!_held)
            {
                throw new InvalidOperationException("Release was called without a matching WaitAsync.");
            }

            if (_waiters.First is { } first)
            {
                next = first.Value;
                _waiters.RemoveFirst();
            }
            else
            {
                _held = false;
            }
        }

        // Ownership moves to the next caller while _held stays true, so nobody can slip in between.
        next?.TrySetResult();
    }

    /// <summary>
    /// Removes a cancelled waiter. If <see cref="Release"/> already took it off the queue, the lock was handed to it
    /// and the waiter finishes normally and releases as usual, so cancelling never leaks the lock.
    /// </summary>
    private void Cancel(LinkedListNode<TaskCompletionSource> node, CancellationToken token)
    {
        bool removed;
        lock (_sync)
        {
            removed = node.List is not null;
            if (removed)
            {
                _waiters.Remove(node);
            }
        }

        if (removed)
        {
            node.Value.TrySetCanceled(token);
        }
    }
}
