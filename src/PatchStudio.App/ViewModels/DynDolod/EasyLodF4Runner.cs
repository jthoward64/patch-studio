// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Adds EasyLODF4 layers to a project, changes their settings, and makes distant terrain, objects and grass for them.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="setup">What it runs with.</param>
internal sealed class EasyLodF4Runner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    LodQuestions questions,
    Func<LodSetup> setup) : ToolRunner<EasyLodF4Settings>(session, change, builds), ILodRunner
{
    /// <summary>Whether it makes them for the project's game.</summary>
    public static bool Makes(ProjectSession open) => open.Records.Data.Source.Release is GameRelease.Fallout4;

    protected override string Name => "EasyLODF4";

    /// <inheritdoc/>
    public Task<bool> BuildAsync(string layer, bool fresh, CancellationToken batch)
    {
        var cache = setup().EasyLodF4Cache;
        return RunAsync(
            layer,
            (open, mod, progress, log, cancel) => LodRunner.Made(
                new EasyLodF4Maker(open, cache).Run(layer, mod, fresh, new StageProgress<LodProgress>(progress, at => (LodText.Of(at), at.Share)), log, cancel), Strings.LodNoticeTitle, Formats.EasyLodF4NoticeIntro),
            batch);
    }

    /// <inheritdoc/>
    public Task SetUpAsync(string layer) => throw new NotSupportedException("It is set up only in its layer's settings");

    protected override Task<bool> BuildAsync(string layer, CancellationToken batch) => BuildAsync(layer, fresh: false, batch);

    protected override async Task<EasyLodF4Settings?> AskAsync(ProjectSession open, string? layer, EasyLodF4Settings? before, SaveChoice saving)
    {
        var data = open.Records.Data;
        var asked = await Task.Run(() => new EasyLodF4ViewModel(EasyLodF4Maker.Worlds(data), before ?? EasyLodF4Settings.Default, SavesOf(data.Source)) { Saving = saving }).ConfigureAwait(true);
        return await questions.EasyLodF4.Handle(asked).ConfigureAwait(true) ? asked.Settings : null;
    }

    protected override string Said(RunFailedException failed) => failed is LodFailedException { Failure: LodFailure.Crashed } ? Strings.EasyLodF4Crashed : base.Said(failed);

    // beside the user's INIs
    private static string? SavesOf(DataSource source) =>
        source.IniFiles.Reverse().Select(i => Path.Combine(Path.GetDirectoryName(i)!, "Saves")).FirstOrDefault(Directory.Exists);
}
