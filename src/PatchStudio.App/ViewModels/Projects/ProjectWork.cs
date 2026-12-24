// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The runs of work going on in a project and what they say, all stopped once the project closes.</summary>
/// <remarks>What is said may come from any thread, also after the project closed, when it is ignored; the rest is for the UI thread.</remarks>
internal sealed class ProjectWork : IObserver<BusyWork?>, IDisposable
{
    private readonly BehaviorSubject<BusyWork?> _shown = new(null);
    private readonly Lock _gate = new();
    private readonly List<WorkRun> _runs = [];
    private TaskCompletionSource? _ended;
    private bool _disposed;

    /// <summary>What the work going on last said; null while it says nothing.</summary>
    public IObservable<BusyWork?> Shown => _shown;

    public bool IsGoing => _runs.Count > 0;

    /// <summary>Starts a run, which goes on until it is disposed; one started once the project has closed is stopped at once.</summary>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public WorkRun Begin(CancellationToken batch = default)
    {
        var run = new WorkRun(this, batch);
        _runs.Add(run);
        if (_disposed)
        {
            run.Cancel();
        }
        return run;
    }

    /// <summary>Asks every run going on to stop, and waits until they have ended.</summary>
    public Task StopAsync()
    {
        foreach (var run in _runs.ToList())
        {
            run.Cancel();
        }
        return _runs.Count == 0 ? Task.CompletedTask : (_ended ??= new(TaskCreationOptions.RunContinuationsAsynchronously)).Task;
    }

    public void OnNext(BusyWork? value)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                _shown.OnNext(value);
            }
        }
    }

    public void OnError(Exception error) => throw new NotSupportedException();

    public void OnCompleted() => throw new NotSupportedException();

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _shown.Dispose();
        }
        _ = StopAsync();
    }

    internal void End(WorkRun run)
    {
        if (_runs.Remove(run) && _runs.Count == 0)
        {
            _ended?.SetResult();
            _ended = null;
        }
    }
}
