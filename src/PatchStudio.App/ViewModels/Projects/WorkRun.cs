// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>One run of a project's work, going on until disposed.</summary>
internal sealed class WorkRun : IDisposable
{
    private readonly ProjectWork _work;
    private readonly CancellationTokenSource _cancel;
    private bool _ended;

    internal WorkRun(ProjectWork work, CancellationToken batch)
    {
        _work = work;
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(batch);
    }

    /// <summary>Stops the run, by the user or as the project closes.</summary>
    public CancellationToken Token => _cancel.Token;

    public bool IsCancellationRequested => _cancel.IsCancellationRequested;

    public void Cancel()
    {
        // stopping one run can end another at once
        if (!_ended)
        {
            _cancel.Cancel();
        }
    }

    public void Dispose()
    {
        _ended = true;
        _cancel.Dispose();
        _work.End(this);
    }
}
