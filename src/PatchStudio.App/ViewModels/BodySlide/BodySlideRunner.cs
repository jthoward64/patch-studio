// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Adds BodySlide layers to a project and builds what they have built.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="working">Where the work reports how far it is, and null once it ends.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="watch">Moves the project to the modlist as it is now.</param>
/// <param name="notice">Tells of outfits that were not built.</param>
/// <param name="folder">Finds the mod the files go into.</param>
/// <param name="cache">Where runs' folders are made.</param>
/// <param name="built">Told once files were built.</param>
/// <param name="activate">Makes a layer the active one.</param>
internal sealed class BodySlideRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    ProjectWork working,
    Action<string[]> problems,
    ModlistWatch watch,
    Notices notice,
    BuiltModFolder folder,
    Func<string> cache,
    Action built,
    Func<string, Task> activate) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is OutfitChoices;

    Task ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Where its runs' folders are made unless told otherwise.</summary>
    public static string DefaultCache => Path.Combine(CacheFolder.Root, "bodyslide");

    /// <summary>Adds a layer with nothing chosen yet, for the BodySlide view to fill.</summary>
    /// <param name="custom">Whether it has outfits with settings of their own rather than groups.</param>
    public async Task AddAsync(bool custom = false)
    {
        if (session() is not { } open)
        {
            return;
        }
        bool any;
        using var run = working.Begin();
        working.OnNext(new BusyWork(Strings.BodySlideReading, null));
        try
        {
            any = await Task.Run(() => BodySlideData.Of(open.Records.Data).Outfits.Count > 0).ConfigureAwait(true);
        }
        finally
        {
            working.OnNext(null);
        }
        if (run.IsCancellationRequested)
        {
            return;
        }
        if (!any)
        {
            problems([Strings.BodySlideNoOutfits]);
            return;
        }
        await AddLayerAsync(custom ? OutfitChoices.NoneCustom : OutfitChoices.None).ConfigureAwait(true);
    }

    /// <summary>Puts outfits of a layer, as the project has them built, into the topmost custom layer above it, or a new one, and makes that the active one.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="outfits">The outfits.</param>
    public async Task CustomizeAsync(string layer, IReadOnlyCollection<OutfitId> outfits)
    {
        if (session() is not { } open)
        {
            return;
        }
        var (data, project) = (BodySlideData.Of(open.Records.Data), open.Project);
        var custom = project.Layers.Where(l => l.Settings is OutfitChoices { Custom: not null }).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        if (StackOrder.Layers(project.Stack).Select(l => l.Layer).SkipWhile(l => l != layer).LastOrDefault(custom.Contains) is { } above)
        {
            await change((s, p) => s.Edit(now => CustomOutfits.Add(now, data, above, outfits), p)).ConfigureAwait(true);
            await activate(above).ConfigureAwait(true);
            return;
        }
        await AddLayerAsync(new() { Custom = outfits.ToDictionary(o => o, o => CustomOutfits.SettingsOf(project, data, o)) }).ConfigureAwait(true);
    }

    /// <summary>Has the first enabled BodySlide layer building groups in one shape build the outfits too, each chosen by itself, and makes it the active
    /// one; adds a layer building them when the project has none.</summary>
    /// <param name="outfits">The outfits.</param>
    public async Task ChooseAsync(IReadOnlyCollection<OutfitId> outfits)
    {
        if (session() is not { } open)
        {
            return;
        }
        if (open.Project.Enabled(open.LayerOrder).FirstOrDefault(l => l.Settings is OutfitChoices { Custom: null }) is { Settings: OutfitChoices choices } layer)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer.Id, choices with { Outfits = choices.Outfits.Union(outfits).ToHashSet() }), p))
                .ConfigureAwait(true);
            await activate(layer.Id).ConfigureAwait(true);
            return;
        }
        await AddLayerAsync(OutfitChoices.None with { Outfits = outfits.ToHashSet() }).ConfigureAwait(true);
    }

    private Task AddLayerAsync(OutfitChoices choices) => change((s, p) =>
        s.AddLayer(id => new RulesLayer(id, choices.Custom is null ? "BodySlide" : Strings.BodySlideCustomName, EspWriter.Id) { Settings = choices }, p));

    /// <summary>Builds what the project's BodySlide layers are missing.</summary>
    /// <param name="layer">The ID of the only layer to build; null for all.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public async Task BuildAsync(string? layer = null, CancellationToken batch = default)
    {
        if (session() is not { } asked || await folder.FindAsync(asked).ConfigureAwait(true) is not { } mod)
        {
            return;
        }
        using var cancel = working.Begin(batch);
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var log = new ToolLog();
        var work = new ToolWork(text => working.OnNext(text is null ? null : new BusyWork(text, null, stop, Counted: true, Log: log)), cancel.Token, log);
        try
        {
            if (!await watch.FollowAsync(work).ConfigureAwait(true) || session() is not { } open)
            {
                return;
            }
            work.Say(Strings.BodySlideReading);
            var builder = new OutfitBuilder(open, cache());
            var status = await Task.Run(() => layer is null ? builder.Status(mod) : builder.Status(mod, layer), cancel.Token).ConfigureAwait(true);
            var total = status.Todo.Count;
            var building = true;
            void Say(int done)
            {
                // a report can come after the end
                if (building)
                {
                    working.OnNext(new BusyWork(Formats.Format(Formats.BodySlideBuilding, done, total), total == 0 ? null : (double)done / total, stop, Counted: true, Log: log));
                }
            }
            Say(0);
            BuildOutcome outcome;
            try
            {
                outcome = await Task.Run(() => builder.Build(status, mod, new Progress<int>(Say), log, cancel.Token), CancellationToken.None).ConfigureAwait(true);
            }
            finally
            {
                building = false;
            }
            work.Say(null);
            string[] lines =
            [
                .. outcome.Failed.Select(f => Punctuation.Labeled(f.Build.Outfit.Id.Name, f.Reason.Length > 0 ? f.Reason : Strings.BodySlideNoReason)),
                .. outcome.Kept.Select(p => ProblemText.Of(p)),
            ];
            if (lines.Length > 0)
            {
                await notice.TellAsync(new NoticeList(Strings.BodySlideFailedTitle, Formats.Format(Formats.BodySlideFailedIntro, lines.Length, outcome.Built), lines)).ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (BuildFailedException failed)
        {
            problems([BodySlideText.Of(failed)]);
        }
        finally
        {
            work.Say(null);
            built();
        }
    }

    /// <summary>How each enabled BodySlide layer stands, by ID; none when there are no such layers.</summary>
    /// <remarks>Reads the files of the outfits they choose; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open)
    {
        var enabled = open.Project.Enabled(open.LayerOrder);
        List<RulesLayer> layers = [.. enabled.Where(l => l.Settings is OutfitChoices)];
        if (layers.Count == 0)
        {
            return new Dictionary<string, LayerBuild>();
        }
        var data = open.Records.Data;
        var mod = new BuiltMod(open.BuiltFolder ?? "");
        var parts = mod.Parts;
        var status = BuildStatus.Of(data, BodySlideData.Of(data), enabled, mod);
        return layers.ToDictionary(l => l.Id, l => StateOf(l.Id, status, parts), StringComparer.Ordinal);
    }

    private static LayerBuild StateOf(string layer, BuildStatus status, IReadOnlyDictionary<string, BuiltPart> parts)
    {
        var wanted = status.Plan.Builds.Where(b => b.Layer == layer).ToList();
        var wrong = status.Plan.Problems.Where(p => p.Layer == layer).ToList();
        var (todo, gone) = (status.Todo.Count(t => t.Build.Layer == layer), status.Gone.Count(g => parts[g].Layer == layer));
        var there = wanted.Count(b => parts.ContainsKey(b.Outfit.Output));
        List<string> reasons =
        [
            .. todo > 0 ? [Formats.Format(Formats.BodySlideTodo, todo, wanted.Count)] : Array.Empty<string>(),
            .. gone > 0 ? [Formats.Format(Formats.BodySlideGone, gone)] : Array.Empty<string>(),
            .. status.Edited.Where(b => b.Layer == layer).Take(Listed).Select(b => Formats.Format(Formats.BodySlideEdited, b.Outfit.Output)),
            .. wrong.Take(Listed).Select(BodySlideText.Of),
            .. wrong.Count > Listed ? [Formats.Format(Formats.BodySlideMoreProblems, wrong.Count - Listed)] : Array.Empty<string>(),
        ];
        var tag = todo > 0 && there == 0 ? Strings.LayerNotBuilt
            : todo > 0 || gone > 0 ? Strings.BodySlideOutOfDate
            : wrong.Exists(p => p.Stops) ? Strings.BodySlideIncomplete
            : null;
        return new(Formats.Format(Formats.BodySlideDetail, wanted.Count - todo, wanted.Count), tag, reasons.Count > 0 ? string.Join('\n', reasons) : null);
    }

    // a problem of each of thousands of outfits is not a tooltip
    private const int Listed = 6;
}
