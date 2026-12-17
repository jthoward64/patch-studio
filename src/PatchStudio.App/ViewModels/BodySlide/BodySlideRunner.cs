// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.BodySlide;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using PatchStudio.VirtualFolder;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Adds BodySlide layers to a project, changes what they have built, and builds it.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="working">Where the work reports how far it is, and null once it ends.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="watch">Moves the project to the modlist as it is now.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="programs">Finds BodySlide, and keeps the one the user chose.</param>
/// <param name="cache">Where runs' folders are made.</param>
/// <param name="built">Told once files were built.</param>
internal sealed class BodySlideRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    IObserver<BusyWork?> working,
    Action<string[]> problems,
    ModlistWatch watch,
    BodySlideQuestions questions,
    Func<BodySlidePrograms> programs,
    Func<string> cache,
    Action built)
{
    /// <summary>Where its runs' folders are made unless told otherwise.</summary>
    public static string DefaultCache => Path.Combine(CacheFolder.Root, "bodyslide");

    /// <summary>Asks what to build, then adds a layer for it.</summary>
    public async Task AddAsync()
    {
        if (await ChosenAsync(OutfitChoices.None).ConfigureAwait(true) is { } choices)
        {
            await change((s, p) => s.Edit(
                project => LayerOperations.Add(project, new RulesLayer(LayerOperations.NewId(project), "BodySlide", EspWriter.Id) { Outfits = choices }), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Asks again what a layer has built.</summary>
    public async Task ChooseAsync(string layer)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Outfits is { } before && await ChosenAsync(before).ConfigureAwait(true) is { } choices && choices != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, choices), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Builds what the project's BodySlide layers are missing.</summary>
    public async Task BuildAsync()
    {
        if (await ProgramAsync().ConfigureAwait(true) is not { } program || session() is not { } asked || await FolderAsync(asked).ConfigureAwait(true) is not { } folder)
        {
            return;
        }
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var work = new ToolWork(text => working.OnNext(text is null ? null : new BusyWork(text, null, stop)), cancel.Token);
        try
        {
            if (!await watch.FollowAsync(work).ConfigureAwait(true) || session() is not { } open)
            {
                return;
            }
            work.Say(Strings.BodySlideReading);
            var builder = new OutfitBuilder(open, program, cache());
            var status = await Task.Run(() => builder.Status(folder), cancel.Token).ConfigureAwait(true);
            var total = status.Todo.Count;
            var building = true;
            void Say(int done)
            {
                // a report can come after the end
                if (building)
                {
                    working.OnNext(new BusyWork(Formats.Format(Formats.BodySlideBuilding, done, total), total == 0 ? null : (double)done / total, stop));
                }
            }
            Say(0);
            BuildOutcome outcome;
            try
            {
                outcome = await Task.Run(() => builder.Build(status, folder, new Progress<int>(Say), cancel.Token), CancellationToken.None).ConfigureAwait(true);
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
                await questions.Notice.Handle(new NoticeList(Strings.BodySlideFailedTitle, Formats.Format(Formats.BodySlideFailedIntro, lines.Length, outcome.Built), lines)).ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (BuildFailedException failed)
        {
            problems([BodySlideText.Of(failed)]);
        }
        catch (MountException failed)
        {
            problems([MountText.Of(failed)]);
        }
        finally
        {
            work.Say(null);
            built();
        }
    }

    /// <summary>How each enabled BodySlide layer stands, by ID; none when there are no such layers.</summary>
    /// <remarks>Reads the files of the outfits they choose; not for the UI thread.</remarks>
    public IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open)
    {
        var enabled = open.Project.Enabled(open.LayerOrder);
        List<RulesLayer> layers = [.. enabled.Where(l => l.Outfits is not null)];
        if (layers.Count == 0)
        {
            return new Dictionary<string, LayerBuild>();
        }
        var data = open.Records.Data;
        var mod = new BuiltMod(open.BuiltFolder ?? "");
        var parts = mod.Parts;
        var status = BuildStatus.Of(data, BodySlideData.Of(data), enabled, mod, programs().Find()?.Version() ?? "");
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
        var tag = todo > 0 && there == 0 ? Strings.BodySlideNotBuilt
            : todo > 0 || gone > 0 ? Strings.BodySlideOutOfDate
            : wrong.Exists(p => p.Stops) ? Strings.BodySlideIncomplete
            : null;
        return new(Formats.Format(Formats.BodySlideDetail, wanted.Count - todo, wanted.Count), tag, reasons.Count > 0 ? string.Join('\n', reasons) : null);
    }

    // a problem of each of thousands of outfits is not a tooltip
    private const int Listed = 6;

    private async Task<OutfitChoices?> ChosenAsync(OutfitChoices before)
    {
        if (session() is not { } open)
        {
            return null;
        }
        BodySlideViewModel asked;
        working.OnNext(new BusyWork(Strings.BodySlideReading, null));
        try
        {
            asked = await Task.Run(() => new BodySlideViewModel(open.Records.Data, BodySlideData.Of(open.Records.Data), before)).ConfigureAwait(true);
        }
        finally
        {
            working.OnNext(null);
        }
        if (asked.Outfits.Count == 0)
        {
            problems([Strings.BodySlideNoOutfits]);
            return null;
        }
        return await questions.Choices.Handle(asked).ConfigureAwait(true) ? asked.Choices : null;
    }

    private async Task<BodySlideProgram?> ProgramAsync()
    {
        var known = programs();
        if (await Task.Run(known.Find).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        if (await questions.Program.Handle(Unit.Default).ConfigureAwait(true) is not { } path)
        {
            return null;
        }
        known.Keep(path);
        return new(path);
    }

    // the mod the files go into, which the user is told of before it is made
    private async Task<string?> FolderAsync(ProjectSession open)
    {
        if (open.BuiltFolder is { } folder)
        {
            return folder;
        }
        if (open.Records.Data.Source.ModsDirectory is not { } mods)
        {
            if (await questions.Folder.Handle(Unit.Default).ConfigureAwait(true) is not { } picked)
            {
                return null;
            }
            if (Takes(picked, open.Project.Id))
            {
                return picked;
            }
            problems([ProblemText.Of(new ForeignFolder(picked))]);
            return null;
        }
        var name = open.Installed is { Mods: [var installed, ..] } ? installed : FileNames.Safe(open.Project.Name);
        var mod = Enumerable.Range(2, int.MaxValue - 2).Select(i => $"{name} {i}").Prepend(name).First(n => Takes(Path.Combine(mods, n), open.Project.Id));
        var target = Path.Combine(mods, mod);
        return ExportedMods.ProjectOf(target) == open.Project.Id
            || await questions.NewMod.AskAsync(new Confirmation(
                Strings.BodySlideModTitle, Formats.Format(Formats.BodySlideModIntro, mod, mods), Strings.BodySlideModConfirm)).ConfigureAwait(true)
            ? target
            : null;
    }

    // neither someone else's files nor another project's
    private static bool Takes(string folder, Guid project) => !ExportedMods.Foreign(folder) && (ExportedMods.ProjectOf(folder) ?? project) == project;
}
