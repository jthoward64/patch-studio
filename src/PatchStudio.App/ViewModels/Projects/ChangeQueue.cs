// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reactive.Subjects;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A project's changes, run one at a time in the order asked off the UI thread, the project held from the first asked until the last is shown.</summary>
internal sealed class ChangeQueue : IDisposable
{
    private readonly BehaviorSubject<BusyWork?> _changing = new(null);
    private Task _last = Task.CompletedTask;
    private int _asked;
    private bool _disposed;

    /// <summary>What the change running is doing; null while none is asked.</summary>
    public IObservable<BusyWork?> Changing => _changing;

    /// <summary>Whether a change asked for is not in the project yet.</summary>
    public bool IsChanging => _asked > 0;

    /// <summary>Waits until every change asked for is in the project or has failed, those asked meanwhile too.</summary>
    public async Task EmptyAsync()
    {
        while (_asked > 0)
        {
            await _last.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
        }
    }

    /// <param name="session">The project as it is open once the change's turn comes.</param>
    /// <param name="change">The change.</param>
    /// <param name="shown">
    /// Shows what the change left, given the session as the change left it and whether it changed the records the project created; runs on the UI
    /// thread before the next change starts, and not once the queue is disposed.
    /// </param>
    public Task ApplyAsync(Func<ProjectSession> session, Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change, Action<ReplayResult, SessionSnapshot, bool> shown) =>
        InTurnAsync(() => RunAsync(session(), change, shown));

    /// <summary>Does other work on the project between its changes, after those asked before it and before any asked after.</summary>
    /// <param name="work">The work, started on the UI thread; not once the queue is disposed.</param>
    public Task InTurnAsync(Func<Task> work)
    {
        if (_disposed)
        {
            return Task.CompletedTask;
        }
        _asked++;
        _changing.OnNext(new BusyWork(Strings.UpdatingProject, null));
        return _last = AfterAsync(_last);

        async Task AfterAsync(Task previous)
        {
            try
            {
                await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
                if (!_disposed)
                {
                    await work().ConfigureAwait(true);
                }
            }
            finally
            {
                if (--_asked == 0 && !_disposed)
                {
                    _changing.OnNext(null);
                }
            }
        }
    }

    private async Task RunAsync(
        ProjectSession session, Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change, Action<ReplayResult, SessionSnapshot, bool> shown)
    {
        var created = session.Created;
        (ReplayResult Replay, SessionSnapshot Now) changed;
        var running = true;
        var progress = new Progress<ChangeProgress>(p =>
        {
            if (running && !_disposed)
            {
                _changing.OnNext(Work(p));
            }
        });
        try
        {
            changed = await Task.Run(() => (change(session, progress), session.Now)).ConfigureAwait(true);
        }
        finally
        {
            running = false;
        }
        if (_disposed)
        {
            return;
        }
        shown(changed.Replay, changed.Now, !created.SetEquals(session.Created));
    }

    private static BusyWork Work(ChangeProgress progress) => new(
        progress.Stage switch
        {
            ChangeStage.Resolving => Strings.WorkingOutRules,
            ChangeStage.Replaying => Strings.UpdatingProject,
            _ => throw new UnreachableException(),
        },
        progress.Done);

    public void Dispose()
    {
        _disposed = true;
        _changing.Dispose();
    }
}
