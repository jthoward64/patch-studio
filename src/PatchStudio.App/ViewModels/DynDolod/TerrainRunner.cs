// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Runs xLODGen for its layers.</summary>
/// <inheritdoc/>
internal sealed class TerrainRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    LodQuestions questions,
    Func<LodSetup> setup,
    Func<PatchStudio.Tools.ToolDownloads> downloads)
    : LodRunner<TerrainSettings, TerrainProgram>(session, change, builds, questions, setup, downloads)
{
    private readonly LodQuestions _questions = questions;

    protected override string Name => "xLODGen";

    protected override (string Title, string File, Uri Page) Wanted => (Strings.TerrainPickProgram, TerrainProgram.FileName, new("https://dyndolod.info/Help/xLODGen"));

    protected override (string Title, CompositeFormat Intro) Notice => (Strings.LodNoticeTitle, Formats.TerrainNoticeIntro);

    protected override TerrainSettings? Of(RulesLayer layer) => layer.Terrain;

    protected override RulesLayer Set(RulesLayer layer, TerrainSettings settings) => layer with { Terrain = settings };

    protected override Project Choose(Project project, string layer, TerrainSettings settings) => LayerOperations.Choose(project, layer, settings);

    protected override TerrainProgram? Find(LodSetup setup) => setup.FindTerrain();

    protected override TerrainProgram Keep(LodSetup setup, string path)
    {
        setup.Terrain.Keep(path);
        return new(path);
    }

    protected override async Task<TerrainSettings?> AskAsync(ProjectSession open, TerrainProgram program, string? layer, TerrainSettings? before, SaveChoice saving)
    {
        var asked = await Task.Run(() => new TerrainViewModel(TerrainProgram.Worlds(open.Records.Data), before ?? TerrainSettings.Default) { Saving = saving }).ConfigureAwait(true);
        return await _questions.Terrain.Handle(asked).ConfigureAwait(true) ? asked.Settings : null;
    }

    protected override LodOutcome Run(With with, string layer, string mod, bool fresh, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel) =>
        Maker(with).Run(layer, mod, progress, log, cancel);

    protected override (TerrainSettings Settings, LodOutcome? Outcome) SetUp(With with, string layer, string mod, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel) =>
        Maker(with).SetUp(layer, mod, progress, log, cancel);

    private static TerrainMaker Maker(With with) => new(with.Open, with.Program, with.Setup.Cache, with.Setup.Host, with.Ask);
}
