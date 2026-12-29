// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Adds lodlite layers to a project, changes their settings, and makes distant terrain, objects and trees for them.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="setup">What it runs with.</param>
internal sealed class LodliteRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    LodQuestions questions,
    Func<LodSetup> setup) : ToolRunner<LodliteSettings>(session, change, builds), ILodRunner
{
    protected override string Name => "lodlite";

    /// <inheritdoc/>
    public Task<bool> BuildAsync(string layer, bool fresh, CancellationToken batch)
    {
        var cache = setup().LodliteCache;
        return RunAsync(
            layer,
            (open, mod, progress, log, cancel) =>
            {
                var outcome = new LodliteMaker(open, cache).Run(layer, mod, fresh, new StageProgress<LodProgress>(progress, at => (LodText.Of(at), at.Share)), log, cancel);
                return LodRunner.Made(outcome, Strings.LodNoticeTitle, Formats.LodliteNoticeIntro, PluginWarning(open.Records.Data));
            },
            batch);
    }

    /// <inheritdoc/>
    public Task SetUpAsync(string layer) => throw new NotSupportedException("It is set up only in its layer's settings");

    protected override Task<bool> BuildAsync(string layer, CancellationToken batch) => BuildAsync(layer, fresh: false, batch);

    protected override async Task<LodliteSettings?> AskAsync(ProjectSession open, string? layer, LodliteSettings? before, SaveChoice saving)
    {
        var data = open.Records.Data;
        var asked = await Task.Run(() => new LodliteViewModel(LodliteMaker.Worlds(data), before ?? LodliteSettings.Default, PluginWarning(data)) { Saving = saving }).ConfigureAwait(true);
        return await questions.Lodlite.Handle(asked).ConfigureAwait(true) ? asked.Settings : null;
    }

    protected override string Said(RunFailedException failed) => failed is LodFailedException { Failure: LodFailure.Crashed } ? Strings.LodliteCrashed : base.Said(failed);

    /// <summary>What is wrong with lodlite's plugin in the modlist; null when it is the one for what is made here.</summary>
    internal static string? PluginWarning(GameData data) => LodlitePlugin.In(data) switch
    {
        null => Formats.Format(Formats.LodlitePluginMissing, LodlitePlugin.Wanted),
        var version when version != LodlitePlugin.Wanted => Formats.Format(Formats.LodlitePluginOther, LodlitePlugin.Wanted),
        _ => null,
    };
}
