// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Runs TexGen and DynDOLOD for their layers.</summary>
/// <inheritdoc/>
internal sealed class DynDolodRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    LodQuestions questions,
    Func<LodSetup> setup,
    Func<PatchStudio.Tools.ToolDownloads> downloads)
    : LodRunner<LodSettings, LodProgram>(session, change, builds, questions, setup, downloads)
{
    private readonly LodQuestions _questions = questions;

    protected override string Name => "DynDOLOD";

    protected override (string Title, string File, Uri Page) Wanted => (Strings.LodPickProgram, LodProgram.FileName, new("https://dyndolod.info/"));

    protected override (string Title, CompositeFormat Intro) Notice => (Strings.LodNoticeTitle, Formats.LodNoticeIntro);

    protected override LodSettings? Of(RulesLayer layer) => layer.Lod;

    protected override RulesLayer Set(RulesLayer layer, LodSettings settings) => layer with { Lod = settings };

    protected override Project Choose(Project project, string layer, LodSettings settings) => LayerOperations.Choose(project, layer, settings);

    protected override LodProgram? Find(LodSetup setup) => setup.Find();

    protected override LodProgram Keep(LodSetup setup, string path)
    {
        setup.Programs.Keep(path);
        return new(path);
    }

    protected override async Task<LodSettings?> AskAsync(ProjectSession open, LodProgram program, string? layer, LodSettings? before, SaveChoice saving)
    {
        var asked = await Task.Run(() => new LodViewModel(program.Preset(), program.Worlds(open.Records.Data), before ?? LodSettings.Default, LodChecks.Of(open, layer)) { Saving = saving })
            .ConfigureAwait(true);
        return await _questions.Settings.Handle(asked).ConfigureAwait(true) ? asked.Settings : null;
    }

    protected override LodOutcome Run(With with, string layer, string mod, bool fresh, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel) =>
        Maker(with).Run(layer, mod, fresh, progress, log, cancel);

    protected override (LodSettings Settings, LodOutcome? Outcome) SetUp(With with, string layer, string mod, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel) =>
        Maker(with).SetUp(layer, mod, progress, log, cancel);

    private static LodMaker Maker(With with) => new(with.Open, with.Program, with.Setup.Cache, with.Setup.Host, with.Ask);
}
