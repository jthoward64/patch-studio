// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.Settings;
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
/// <param name="askSource">Asks whether to build one from a source not trusted yet.</param>
/// <param name="askWrites">Asks whether to run one that can write to disk itself.</param>
/// <param name="cache">Where checkouts, builds and runs are kept.</param>
/// <param name="configs">Finds Synthesis's settings for the modlist, and keeps those the user picks.</param>
/// <param name="trusted">Where the user let patchers be built from on this computer.</param>
internal sealed class SynthesisRunner(
    Func<ProjectSession?> session,
    ToolLayers layers,
    Func<CancellationToken, Task<IReadOnlyList<RegistryPatcher>>> registry,
    Func<PatcherTools> tools,
    Interaction<SynthesisToolsViewModel, bool> askTools,
    Interaction<SynthesisPickerViewModel, bool> askPatcher,
    Interaction<SynthesisSettingsViewModel, bool> askSettings,
    Interaction<Confirmation, bool> askSource,
    Interaction<Confirmation, bool> askWrites,
    Func<string> cache,
    Func<SynthesisConfigs> configs,
    Func<TrustedSources> trusted)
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
            trusted().Keep(AddressOf(source));
            await RunAsync(source, null, null, CancellationToken.None).ConfigureAwait(true);
        }
    }

    /// <summary>Runs the patcher that made the layer again into it, asking for its settings from those it ran with; first whether to build it at all when its
    /// source, which the project names, was never trusted on this computer.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public async Task RerunAsync(string layer, CancellationToken batch = default)
    {
        if (session() is { } open && open.Project.Layers.FirstOrDefault(l => l.Id == layer) is { } made && SynthesisLayers.SourceOf(made) is { } source
            && await MayBuildAsync(source).ConfigureAwait(true)
            && await HasToolsAsync(source.Repository is not null, source.Repository is not null).ConfigureAwait(true))
        {
            await RunAsync(source, made.Run!.Settings.GetValueOrDefault("settings") as string, layer, batch).ConfigureAwait(true);
        }
    }

    private async Task<bool> MayBuildAsync(PatcherSource source)
    {
        var address = AddressOf(source);
        if (trusted().Has(address))
        {
            return true;
        }
        var where = Punctuation.Labeled(source.Repository is null ? Strings.SynthesisFolder : Strings.SynthesisRepository, Plain(address))
            + "\n" + Punctuation.Labeled(Strings.SynthesisProject, Plain(source.Project));
        if (!await askSource.AskAsync(new Confirmation(Strings.SynthesisSourceTitle, Formats.Format(Formats.SynthesisSourceIntro, Plain(source.Name), where), Strings.SynthesisSourceConfirm)).ConfigureAwait(true))
        {
            return false;
        }
        trusted().Keep(address);
        return true;
    }

    private static string AddressOf(PatcherSource source) =>
        source.Repository ?? (source.Folder is { Length: > 0 } folder ? Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) : "");

    // a project can hold characters that reorder or hide the others
    private static string Plain(string text) => string.Concat(text.Select(c =>
        char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ? '\uFFFD' : c));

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
