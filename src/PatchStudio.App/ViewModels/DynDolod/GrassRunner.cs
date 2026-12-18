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

/// <summary>Adds and runs grass cache layers.</summary>
internal sealed class GrassRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    LodQuestions questions,
    Func<LodSetup> setup,
    Func<ToolDownloads> downloads)
    : LodRunner<GrassSettings, GrassProgram>(session, change, builds, questions, setup, downloads)
{
    private readonly LodQuestions _questions = questions;

    protected override string Name => "FasterNGIO";

    protected override (string Title, string File, Uri Page) Wanted => (Strings.GrassPickProgram, GrassProgram.FileName, new("https://github.com/panthuncia/FasterNGIO"));

    protected override ToolDownload? Download => ToolDownload.FasterNgio;

    protected override (string Title, CompositeFormat Intro) Notice => (Strings.GrassNoticeTitle, Formats.GrassNoticeIntro);

    protected override GrassSettings? Of(RulesLayer layer) => layer.Grass;

    protected override RulesLayer Set(RulesLayer layer, GrassSettings settings) => layer with { Grass = settings };

    protected override Project Choose(Project project, string layer, GrassSettings settings) => LayerOperations.Choose(project, layer, settings);

    protected override GrassProgram? Find(LodSetup setup) => setup.FindGrass();

    protected override GrassProgram Keep(LodSetup setup, string path)
    {
        setup.Grass.Keep(path);
        return new(path);
    }

    protected override async Task<GrassSettings?> AskAsync(ProjectSession open, GrassProgram program, string? layer, GrassSettings? before, SaveChoice saving)
    {
        var asked = await Task.Run(() => new GrassViewModel(GrassWorlds.Of(open), before ?? GrassSettings.Default) { Saving = saving }).ConfigureAwait(true);
        return await _questions.Grass.Handle(asked).ConfigureAwait(true) ? asked.Settings : null;
    }

    protected override LodOutcome Run(With with, string layer, string mod, bool fresh, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel) =>
        new GrassMaker(with.Open, with.Program, with.Setup.GrassCache).Run(layer, mod, progress, log, cancel);

    protected override (GrassSettings Settings, LodOutcome? Outcome) SetUp(With with, string layer, string mod, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel) =>
        throw new NotSupportedException("It is set up only in its layer's settings");

    protected override string TextOf(LodProgress progress) => GrassText.Of(progress);

    protected override string TextOf(LodFailedException failed) => GrassText.Of(failed);
}
