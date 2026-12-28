// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Projects;
using PatchStudio.VirtualFolder;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Runs tools on a project into generated layers, telling of the work, of the modlist's files a run touched, and of what went wrong.</summary>
/// <param name="generate">Puts what a tool gave into a new generated layer.</param>
/// <param name="rerun">Puts what a run gave in place of a generated layer's content, by its ID, saying whether the run changed files on disk; false
/// when the user did not keep it.</param>
/// <param name="working">Where the work reports how far it is, and null once it ends.</param>
/// <param name="notice">Tells of the modlist's own files a run changed, and of those it deleted that the modlist keeps.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="watch">Moves the project to the modlist as it is now.</param>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="ready">Before a run into a new layer, sees to the layers below it; false when the run does not go on.</param>
internal sealed class ToolLayers(
    Func<GeneratedStep, Task> generate,
    Func<string, GeneratedStep, bool, Task<bool>> rerun,
    ProjectWork working,
    Notices notice,
    Action<string[]> problems,
    ModlistWatch watch,
    Func<ProjectSession?> session,
    Func<Task<bool>> ready)
{
    /// <summary>Sets a tool up and runs it into a new layer, or again into its own.</summary>
    /// <param name="name">What the tool is called.</param>
    /// <param name="again">The layer it runs into again; null for a new one.</param>
    /// <param name="prepare">Sets the tool up, asking the user for what it needs; null when they do not go on. The tool is disposed after the run.</param>
    /// <param name="cache">Where runs' folders are made.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public async Task RunAsync(string name, string? again, Func<ToolWork, Task<ITool?>> prepare, string cache, CancellationToken batch = default)
    {
        if (again is null && !await ready().ConfigureAwait(true))
        {
            return;
        }
        using var cancel = working.Begin(batch);
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var log = new ToolLog();
        var work = new ToolWork(text => working.OnNext(text is null ? null : new BusyWork(text, null, stop, Counted: true, Log: log)), cancel.Token, log, UntilDone);
        ITool? tool = null;
        IReadOnlyList<string> changed = [];
        try
        {
            tool = await prepare(work).ConfigureAwait(true);
            if (tool is not { } ready)
            {
                return;
            }
            if (!await watch.FollowAsync(work).ConfigureAwait(true) || session() is not { } open)
            {
                return;
            }
            work.Say(Formats.Format(Formats.ToolRunning, name));
            var runner = new ToolRunner(open, cache);
            var output = await Task.Run(() => runner.Run(ready, again, c => changed = c, log, cancel.Token), cancel.Token).ConfigureAwait(true);
            var step = output.Step();
            // until the layer holds them
            using var files = step.Hold();
            work.Say(null);
            var filesChanged = changed.Count > 0;
            // before the layer takes the output, so a rerun's keep question comes after it
            await ShowAsync(Strings.ToolChangedTitle, Formats.ToolChangedFiles, name, changed).ConfigureAwait(true);
            changed = [];
            await ShowAsync(Strings.ToolDeletedTitle, Formats.ToolDeletedFiles, name, output.Deleted).ConfigureAwait(true);
            if (again is null)
            {
                await generate(step).ConfigureAwait(true);
            }
            else
            {
                await rerun(again, step, filesChanged).ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ToolUnavailableException missing)
        {
            problems([missing.Message]);
        }
        catch (NothingMadeException nothing)
        {
            problems([Formats.Format(Formats.ToolNothing, name), .. nothing.Why.Select(w => ProblemText.Of(w))]);
        }
        catch (ToolFailedException failed)
        {
            problems([Formats.Format(Formats.ToolFailed, name, ProblemText.Of(failed)), .. Errors(failed.Output)]);
        }
        catch (ProblemException failed) when (failed.Problem is LayerFileGone or LayerFileChanged)
        {
            problems([Formats.Format(Formats.ToolFailed, name, ProblemText.Of(failed.Problem))]);
        }
        catch (MountException failed)
        {
            problems([Formats.Format(Formats.ToolFailed, name, MountText.Of(failed))]);
        }
        finally
        {
            work.Say(null);
            (tool as IDisposable)?.Dispose();
            await ShowAsync(Strings.ToolChangedTitle, Formats.ToolChangedFiles, name, changed).ConfigureAwait(true);
        }

        // the run waits off the UI thread for the user
        void UntilDone(string text)
        {
            using var pressed = new ManualResetEventSlim();
            using var done = ReactiveCommand.Create(pressed.Set);
            working.OnNext(new BusyWork(text, null, stop, Finish: done, Log: log));
            try
            {
                pressed.Wait(cancel.Token);
            }
            finally
            {
                working.OnNext(new BusyWork(Formats.Format(Formats.ToolRunning, name), null, stop, Counted: true, Log: log));
            }
        }
    }

    private async Task ShowAsync(string title, System.Text.CompositeFormat intro, string name, IReadOnlyList<string> files)
    {
        if (files.Count > 0)
        {
            await notice.TellAsync(new NoticeList(title, Formats.Format(intro, name, files.Count), files)).ConfigureAwait(true);
        }
    }

    // a program's own words for why it failed
    private static IEnumerable<string> Errors(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(l => l.Contains("error", StringComparison.OrdinalIgnoreCase)).Distinct().Take(8);
}
