// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.ViewModels.Projects;
using PatchStudio.VirtualFolder;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>Runs Synthesis patchers on a project: picks one, asks for its settings, runs it into a new layer or again into its own.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="generate">Puts what a patcher gave into a new generated layer.</param>
/// <param name="rerun">Puts what a run gave in place of a generated layer's content, by its ID, saying whether the run changed files on disk; false
/// when the user did not keep it.</param>
/// <param name="working">Where the work reports how far it is, and null once it ends.</param>
/// <param name="registry">Reads Synthesis's registry; none when it cannot.</param>
/// <param name="tools">Finds the programs patchers need.</param>
/// <param name="askTools">Says which programs are missing, asking whether to go on.</param>
/// <param name="askPatcher">Asks which patcher.</param>
/// <param name="askSettings">Asks for its settings.</param>
/// <param name="askWrites">Asks whether to run one that can write to disk itself.</param>
/// <param name="notice">Tells of the modlist's own files a run changed, and of those it deleted that the modlist keeps.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="cache">Where checkouts, builds and runs are kept.</param>
internal sealed class SynthesisRunner(
    Func<ProjectSession?> session,
    Func<GeneratedStep, Task> generate,
    Func<string, GeneratedStep, bool, Task<bool>> rerun,
    IObserver<BusyWork?> working,
    Func<CancellationToken, Task<IReadOnlyList<RegistryPatcher>>> registry,
    Func<PatcherTools> tools,
    Interaction<SynthesisToolsViewModel, bool> askTools,
    Interaction<SynthesisPickerViewModel, bool> askPatcher,
    Interaction<SynthesisSettingsViewModel, bool> askSettings,
    Interaction<Confirmation, bool> askWrites,
    Interaction<NoticeList, System.Reactive.Unit> notice,
    Action<string[]> problems,
    Func<string> cache)
{
    /// <summary>Where Synthesis keeps its work unless told otherwise.</summary>
    public static string DefaultCache => Path.Combine(CacheFolder.Root, "synthesis");

    /// <summary>Asks for a patcher and its settings, then runs it into a new layer.</summary>
    public async Task AddAsync()
    {
        if (session() is not { } open || !await HasToolsAsync(git: true, gitNeeded: false).ConfigureAwait(true))
        {
            return;
        }
        var listed = await registry(CancellationToken.None).ConfigureAwait(true);
        var picker = new SynthesisPickerViewModel(listed, open.Records.Data.Source.Release.ToCategory().ToString());
        if (await askPatcher.Handle(picker).ConfigureAwait(true) && picker.Source is { } source)
        {
            await RunAsync(open, source, null, null).ConfigureAwait(true);
        }
    }

    /// <summary>Runs the patcher that made the layer again into it, asking for its settings from those it ran with.</summary>
    public async Task RerunAsync(string layer)
    {
        if (session() is { } open && open.Project.Layers.FirstOrDefault(l => l.Id == layer) is { } made && SynthesisLayers.SourceOf(made) is { } source
            && await HasToolsAsync(source.Repository is not null, source.Repository is not null).ConfigureAwait(true))
        {
            await RunAsync(open, source, made.Run!.Settings.GetValueOrDefault("settings") as string, layer).ConfigureAwait(true);
        }
    }

    // asks when a program is missing: git for any patcher not picked yet, though one from a folder goes on without it
    private async Task<bool> HasToolsAsync(bool git, bool gitNeeded)
    {
        var found = await Task.Run(tools).ConfigureAwait(true);
        return SynthesisToolsViewModel.Enough(found, git)
            || await askTools.Handle(new SynthesisToolsViewModel(found, tools, gitNeeded, File.Exists("/.flatpak-info"))).ConfigureAwait(true);
    }

    private async Task RunAsync(ProjectSession open, PatcherSource source, string? settings, string? again)
    {
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var layers = new SynthesisLayers(open, cache());
        PreparedPatcher? patcher = null;
        IReadOnlyList<string> changed = [];
        IReadOnlyList<string> deleted = [];
        try
        {
            working.OnNext(new BusyWork(Formats.Format(Formats.SynthesisBuilding, source.Name), null, stop));
            patcher = await Task.Run(() => layers.Prepare(source, cancel.Token), cancel.Token).ConfigureAwait(true);
            working.OnNext(null);
            var asked = new SynthesisSettingsViewModel(patcher, new SynthesisModlist(open), settings);
            if (asked.HasSettings && !await askSettings.Handle(asked).ConfigureAwait(true))
            {
                return;
            }
            if (patcher.WritesToDisk
                && !await askWrites.AskAsync(new Confirmation(Strings.SynthesisWritesTitle, Formats.Format(Formats.SynthesisWritesIntro, source.Name), Strings.SynthesisWritesConfirm))
                    .ConfigureAwait(true))
            {
                return;
            }
            working.OnNext(new BusyWork(Formats.Format(Formats.SynthesisRunning, source.Name), null, stop));
            var (ran, json) = (patcher, asked.Json);
            var step = await Task.Run(() => layers.Run(ran, json, again, c => changed = c, d => deleted = d, cancel.Token), cancel.Token).ConfigureAwait(true);
            // until the layer holds them
            using var files = step.Files.Hold();
            working.OnNext(null);
            var filesChanged = changed.Count > 0;
            await ShowChangedAsync(source, changed).ConfigureAwait(true);
            changed = [];
            await ShowDeletedAsync(source, deleted).ConfigureAwait(true);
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
        catch (PatcherBuildException failed)
        {
            problems([Formats.Format(Formats.SynthesisFailed, source.Name, failed.Message), .. Tail(failed.Output)]);
        }
        catch (MountException failed)
        {
            problems([Formats.Format(Formats.SynthesisFailed, source.Name, failed.Message)]);
        }
        finally
        {
            working.OnNext(null);
            patcher?.Dispose();
            await ShowChangedAsync(source, changed).ConfigureAwait(true);
        }
    }

    // before the layer takes the output, so a rerun's keep question comes after it
    private async Task ShowChangedAsync(PatcherSource source, IReadOnlyList<string> changed)
    {
        if (changed.Count > 0)
        {
            await notice.Handle(new NoticeList(Strings.SynthesisChangedTitle, Formats.Format(Formats.SynthesisChangedFiles, source.Name, changed.Count), changed)).ConfigureAwait(true);
        }
    }

    private async Task ShowDeletedAsync(PatcherSource source, IReadOnlyList<string> deleted)
    {
        if (deleted.Count > 0)
        {
            await notice.Handle(new NoticeList(Strings.SynthesisDeletedTitle, Formats.Format(Formats.SynthesisDeletedFiles, source.Name, deleted.Count), deleted)).ConfigureAwait(true);
        }
    }

    // a build's own words for why it failed sit at its end
    private static IEnumerable<string> Tail(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(l => l.Contains("error", StringComparison.OrdinalIgnoreCase)).Distinct().Take(8);
}
