// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Patching;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Projects;
using PatchStudio.VirtualFolder;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Runs a program for a layer, its files into the project's mod and its content into the layer.</summary>
/// <param name="session">The open project; null until it opens.</param>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="working">Told what is being done; null once it is over.</param>
/// <param name="problems">Shows why a run gave nothing.</param>
/// <param name="notice">Tells what a run left out.</param>
/// <param name="watch">Brings the open modlist up to date first.</param>
/// <param name="folder">Finds the project's mod, asking before one is made.</param>
/// <param name="built">Called once files in the mod may be others.</param>
internal sealed class LayerBuilds(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    ProjectWork working,
    Action<string[]> problems,
    Notices notice,
    ModlistWatch watch,
    BuiltModFolder folder,
    Action built)
{
    /// <summary>What a run is told: the project, its mod's folder, where to say what it is at and how much of that is done, and when to stop.</summary>
    internal delegate LayerMade Program(ProjectSession open, string mod, IProgress<(string Text, double? Share)> progress, ToolLog log, CancellationToken cancel);

    /// <summary>What a run writing only into its layer is told: the project, where to say what it is at and how much of that is done, and when to stop.</summary>
    internal delegate LayerMade LayerProgram(ProjectSession open, IProgress<(string Text, double? Share)> progress, ToolLog log, CancellationToken cancel);

    /// <param name="layer">The layer's ID; null for several at once, whose run gives no step.</param>
    /// <param name="run">Runs the program, off the UI thread.</param>
    /// <param name="said">Words for the program's own failure.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    /// <returns>Whether it got to its end, whatever it could not make; false when stopped, or it failed.</returns>
    public async Task<bool> RunAsync(string? layer, Program run, Func<RunFailedException, string> said, CancellationToken batch) =>
        session() is { } asked && await folder.FindAsync(asked).ConfigureAwait(true) is { } mod
        && await RunAsync(layer, (open, progress, log, cancel) => run(open, mod, progress, log, cancel), said, batch).ConfigureAwait(true);

    /// <summary>Runs a program that writes nothing into the project's mod, so needs none.</summary>
    /// <param name="layer">The layer's ID; null for several at once, whose run gives no step.</param>
    /// <param name="run">Runs the program, off the UI thread.</param>
    /// <param name="said">Words for the program's own failure.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    /// <returns>Whether it got to its end, whatever it could not make; false when stopped, or it failed.</returns>
    public async Task<bool> RunAsync(string? layer, LayerProgram run, Func<RunFailedException, string> said, CancellationToken batch)
    {
        using var cancel = working.Begin(batch);
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var log = new ToolLog();
        var work = new ToolWork(text => working.OnNext(text is null ? null : new BusyWork(text, null, stop, Log: log)), cancel.Token, log);
        try
        {
            if (!await watch.FollowAsync(work).ConfigureAwait(true) || session() is not { } open)
            {
                return false;
            }
            var running = true;
            var progress = new Progress<(string Text, double? Share)>(now =>
            {
                // a report can come after the end
                if (running)
                {
                    working.OnNext(new BusyWork(now.Text, now.Share, stop, Counted: true, Log: log));
                }
            });
            LayerMade outcome;
            try
            {
                outcome = await Task.Run(() => run(open, progress, log, cancel.Token), CancellationToken.None).ConfigureAwait(true);
            }
            finally
            {
                running = false;
            }
            work.Say(null);
            if (outcome.Edit is { } edit)
            {
                await change((s, p) => s.Edit(edit, p)).ConfigureAwait(true);
            }
            if (layer is not null && outcome.Step is { } step)
            {
                await change((s, p) => s.Rerun(layer, step, p)).ConfigureAwait(true);
            }
            if (outcome.Notice is { } left)
            {
                await notice.TellAsync(left).ConfigureAwait(true);
            }
            return true;
        }
        catch (OperationCanceledException)
        {
        }
        catch (ProblemException failed)
        {
            problems([ProblemText.Of(failed.Problem)]);
        }
        catch (MountException failed)
        {
            problems([MountText.Of(failed)]);
        }
        catch (RunFailedException failed)
        {
            Show(said(failed), failed);
        }
        catch (ToolFailedException failed)
        {
            var text = ToolFailureText.Of(failed);
            Show(session()?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Name is { } name ? Formats.Format(Formats.LayerBuildFailed, name, text) : text, failed);
        }
        finally
        {
            work.Say(null);
            built();
        }
        return false;
    }

    private void Show(string text, Exception failed)
    {
        Log.For(FailureLog.Category).Shown(text, failed);
        problems([text]);
    }
}
