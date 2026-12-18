// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>Runs Synthesis patchers on a project: picks one, asks for its settings, runs it into a new layer or again into its own.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="layers">Runs them into layers.</param>
/// <param name="registry">Reads Synthesis's registry; none when it cannot.</param>
/// <param name="tools">Finds the programs patchers need.</param>
/// <param name="askTools">Says which programs are missing, asking whether to go on.</param>
/// <param name="askPatcher">Asks which patcher.</param>
/// <param name="askSettings">Asks for its settings.</param>
/// <param name="askWrites">Asks whether to run one that can write to disk itself.</param>
/// <param name="cache">Where checkouts, builds and runs are kept.</param>
/// <param name="configs">Finds Synthesis's settings for the modlist, and keeps those the user picks.</param>
internal sealed class SynthesisRunner(
    Func<ProjectSession?> session,
    ToolLayers layers,
    Func<CancellationToken, Task<IReadOnlyList<RegistryPatcher>>> registry,
    Func<PatcherTools> tools,
    Interaction<SynthesisToolsViewModel, bool> askTools,
    Interaction<SynthesisPickerViewModel, bool> askPatcher,
    Interaction<SynthesisSettingsViewModel, bool> askSettings,
    Interaction<Confirmation, bool> askWrites,
    Func<string> cache,
    Func<SynthesisConfigs> configs)
{
    /// <summary>Where Synthesis keeps its work unless told otherwise.</summary>
    public static string DefaultCache => Path.Combine(CacheFolder.Root, "synthesis");

    /// <summary>Asks for a patcher and its settings, then runs it into a new layer.</summary>
    public async Task AddAsync()
    {
        if (session()?.Records.Data.Source is not { } data || !await HasToolsAsync(git: true, gitNeeded: false).ConfigureAwait(true))
        {
            return;
        }
        var listed = await registry(CancellationToken.None).ConfigureAwait(true);
        var found = configs();
        var picker = new SynthesisPickerViewModel(listed, data.Release.ToCategory().ToString()) { AsksConfig = found.Found(data) is null, Config = found.Chosen() ?? "" };
        if (await askPatcher.Handle(picker).ConfigureAwait(true) && picker.Source is { } source)
        {
            if (picker.AsksConfig && picker.Config.Trim() is { Length: > 0 } config && config != found.Chosen())
            {
                found.Keep(config);
            }
            await RunAsync(source, null, null, CancellationToken.None).ConfigureAwait(true);
        }
    }

    /// <summary>Runs the patcher that made the layer again into it, asking for its settings from those it ran with.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public async Task RerunAsync(string layer, CancellationToken batch = default)
    {
        if (session() is { } open && open.Project.Layers.FirstOrDefault(l => l.Id == layer) is { } made && SynthesisLayers.SourceOf(made) is { } source
            && await HasToolsAsync(source.Repository is not null, source.Repository is not null).ConfigureAwait(true))
        {
            await RunAsync(source, made.Run!.Settings.GetValueOrDefault("settings") as string, layer, batch).ConfigureAwait(true);
        }
    }

    // asks when a program is missing: git for any patcher not picked yet, though one from a folder goes on without it
    private async Task<bool> HasToolsAsync(bool git, bool gitNeeded)
    {
        var found = await Task.Run(tools).ConfigureAwait(true);
        return SynthesisToolsViewModel.Enough(found, git)
            || await askTools.Handle(new SynthesisToolsViewModel(found, tools, gitNeeded, File.Exists("/.flatpak-info"), OperatingSystem.IsWindows())).ConfigureAwait(true);
    }

    private Task RunAsync(PatcherSource source, string? settings, string? again, CancellationToken batch) =>
        layers.RunAsync(source.Name, again, work => PrepareAsync(source, settings, work), cache(), batch);

    // builds the patcher, then asks for its settings
    private async Task<ITool?> PrepareAsync(PatcherSource source, string? settings, ToolWork work)
    {
        work.Say(Formats.Format(Formats.SynthesisBuilding, source.Name));
        var builds = new SynthesisLayers(cache());
        var patcher = await Task.Run(() => builds.Prepare(source, work.Log, work.Cancel), work.Cancel).ConfigureAwait(true);
        SynthesisTool? tool = null;
        try
        {
            work.Say(null);
            if (session() is not { } open)
            {
                return null;
            }
            var asked = new SynthesisSettingsViewModel(patcher, new SynthesisModlist(open), settings);
            if ((!asked.HasSettings || await askSettings.Handle(asked).ConfigureAwait(true)) && (!patcher.WritesToDisk || await MayWriteAsync(source).ConfigureAwait(true)))
            {
                tool = new SynthesisTool(patcher, asked.Json);
            }
            return tool;
        }
        finally
        {
            if (tool is null)
            {
                patcher.Dispose();
            }
        }
    }

    private Task<bool> MayWriteAsync(PatcherSource source) =>
        askWrites.AskAsync(new Confirmation(Strings.SynthesisWritesTitle, Formats.Format(Formats.SynthesisWritesIntro, source.Name), Strings.SynthesisWritesConfirm));
}
