// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Runs a project's Recipes on records, with the dialogs that ask how and tell what the run left.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Applies a change to the project after those asked before it.</param>
/// <param name="generate">Puts what a run gave into a new generated layer.</param>
/// <param name="working">Where the run reports how far it is, and null once it ends.</param>
/// <param name="disposed">Whether the project has closed, so nothing more is shown.</param>
/// <param name="askRunRecipes">Asks which Recipes to run and how.</param>
/// <param name="askFollowOns">Asks which Trait groups a pass of follow-ons reaches to apply; false to drop the run.</param>
/// <param name="showResult">Shows what a run did; true to flag the records whose suggestions clashed.</param>
/// <param name="remembered">What each type was last run with, kept as each runs.</param>
internal sealed class RecipeRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    Func<GeneratedStep, Task> generate,
    IObserver<BusyWork?> working,
    Func<bool> disposed,
    Interaction<RunRecipesViewModel, bool> askRunRecipes,
    Interaction<FollowOnsViewModel, bool> askFollowOns,
    Interaction<RecipeRunResult, bool> showResult,
    RunSettings remembered)
{
    /// <summary>Asks which Recipes to run on the records and how, then runs them.</summary>
    public async Task AskAndRunAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        if (rows.Count == 0 || session() is not { } open)
        {
            return;
        }
        var asked = Asking(open, rows.CountBy(r => r.Kind.Name).ToDictionary());
        if (await AskAsync(asked).ConfigureAwait(true))
        {
            var names = rows.ToDictionary(r => r.Record.FormKey, r => r.Name);
            await RunAsync(
                rows.Count, s => [.. rows.GroupBy(r => r.Kind).SelectMany(g => s.Contexts(g.Key, g.Select(r => r.Record)))], r => names.GetValueOrDefault(r), asked, null,
                generate, false, None).ConfigureAwait(true);
        }
    }

    /// <summary>Asks which Recipes to run and how, then runs them on every record of each listed type the picked type suggests for.</summary>
    public async Task AskAndRunEverywhereAsync()
    {
        if (session() is not { } open)
        {
            return;
        }
        var catalogs = await Task.Run(() => open.CatalogsFor(RecipeRunType.Of(open.Patchers))).ConfigureAwait(true);
        var counts = catalogs.Where(c => c.Records.Count > 0).ToDictionary(c => c.Kind.Name, c => c.Records.Count);
        if (counts.Count == 0)
        {
            return;
        }
        var asked = Asking(open, counts);
        if (await AskAsync(asked).ConfigureAwait(true))
        {
            var type = asked.Selected.Type;
            await RunAsync(asked.Selected.Records, s => s.EveryRecord(type), _ => null, asked, null, generate, true, None).ConfigureAwait(true);
        }
    }

    // a new run into any type of layer, the active one's type first
    private RunRecipesViewModel Asking(ProjectSession open, IReadOnlyDictionary<string, int> records)
    {
        IReadOnlyList<LayerTarget> targets =
            [new(Core.Export.EspWriter.Id, Strings.WriterPlugin), .. open.Patchers.Writers.Select(w => new LayerTarget(w.Info.Id, WriterText.Name(w.Info)))];
        var active = open.Project.Active;
        return new RunRecipesViewModel(open.Patchers, records, remembered.Of, targets, active is { Run: null } ? active.Target : null);
    }

    private async Task<bool> AskAsync(RunRecipesViewModel asked)
    {
        if (!await askRunRecipes.Handle(asked).ConfigureAwait(true))
        {
            return false;
        }
        if (asked.Selected.Settings.Count > 0)
        {
            remembered.Keep(asked.Selected.Id, asked.Selected.Values);
        }
        return true;
    }

    /// <summary>Asks again how to run a Recipe run's layer, on what it was run with, then runs it again in place: on every record it was asked about,
    /// or only those whose reads changed.</summary>
    /// <param name="layer">The generated layer's ID.</param>
    /// <param name="changedOnly">Whether only the records whose reads changed are asked about again.</param>
    public async Task RerunAsync(string layer, bool changedOnly)
    {
        if (session() is not { } open || open.Project.Layers.FirstOrDefault(l => l.Id == layer) is not { Run: { } made } generated)
        {
            return;
        }
        var every = made.AllRecords ? RecipeRunType.Of(open.Patchers).FirstOrDefault(t => t.Id == made.Generator) : null;
        var (records, only) = await Task.Run(() => Wanted(open, layer, made, every, changedOnly)).ConfigureAwait(true);
        if ((only?.Count ?? records.Count) == 0)
        {
            return;
        }
        var asked = new RunRecipesViewModel(
            open.Patchers, records.CountBy(r => r.RecordType).ToDictionary(), type => type == made.Generator ? made.Settings : remembered.Of(type),
            [new(generated.Target, generated.Target == Core.Export.EspWriter.Id ? Strings.WriterPlugin : open.Writers.FirstOrDefault(w => w.Info.Id == generated.Target) is { } w ? WriterText.Name(w.Info) : generated.Target)]);
        if (asked.Types.FirstOrDefault(t => t.Id == made.Generator) is { IsEnabled: true } type)
        {
            asked.Selected = type;
        }
        if (!await askRunRecipes.Handle(asked).ConfigureAwait(true))
        {
            return;
        }
        await RunAsync(records.Count, _ => records, _ => null, asked, layer, step => change((s, p) => s.Rerun(layer, step, only, p)), made.AllRecords, made.Unfollowed)
            .ConfigureAwait(true);
    }

    // a layer run on every record asks the load order for them again, and when only the changed are wanted, for those it never asked about too
    private static (IReadOnlyList<IRecordContext> Records, IReadOnlySet<FormKey>? Only) Wanted(
        ProjectSession open, string layer, LayerRun made, RecipeRunType? every, bool changedOnly)
    {
        if (!changedOnly)
        {
            return (every is null ? open.Resolved(made.Inputs.Asked.Keys) : open.EveryRecord(every), null);
        }
        var stale = open.StalenessOf(layer).Records.ToHashSet();
        var records = every is null ? open.Resolved(stale) : open.EveryRecord(every, r => stale.Contains(r) || !made.Inputs.Asked.ContainsKey(r));
        return (records, (HashSet<FormKey>)[.. stale, .. records.Select(r => r.FormKey)]);
    }

    private static readonly IReadOnlySet<string> None = new HashSet<string>();

    /// <summary>
    /// Runs Recipes on the records, asks pass by pass which Trait groups to follow on into, running again without those left unticked, and
    /// applies what they pick as one change; then shows what the run did, flagging the records whose picks clashed when asked to.
    /// </summary>
    /// <param name="count">How many records.</param>
    /// <param name="read">The records, of any types, read off the UI thread.</param>
    /// <param name="named">What a record is called in what the run says; its own name when null.</param>
    /// <param name="asked">The run as the dialog leaves it.</param>
    /// <param name="again">The generated layer run again; null for a new run.</param>
    /// <param name="into">Puts what the run gave into its layer.</param>
    /// <param name="allRecords">Whether <paramref name="read"/> gives every record of the types the run suggests for.</param>
    /// <param name="unticked">Trait groups that start unticked when asked about.</param>
    private async Task RunAsync(
        int count, Func<ProjectSession, IReadOnlyList<IRecordContext>> read, Func<FormKey, string?> named, RunRecipesViewModel asked, string? again,
        Func<GeneratedStep, Task> into, bool allRecords, IReadOnlySet<string> unticked)
    {
        var open = session()!;
        var type = asked.Selected;
        var log = Log.For(ProjectLog.Category);
        var ask = asked.Ask(open.Patchers);
        IReadOnlyList<IRecordContext>? records = null;
        IReadOnlyList<IRecordContext> Records()
        {
            if (records is null)
            {
                records = read(open);
                log.RecipeRunning(type.Name, type.Id, type.Version, records.Select(r => r.RecordType), LayerRun.Kept(type.Values));
            }
            return records;
        }
        HashSet<string> unfollowed = [with(StringComparer.Ordinal)], decided = [with(StringComparer.Ordinal)];
        if (await RunOnceAsync(open, count, Records, ask, again, allRecords).ConfigureAwait(true) is not { } run)
        {
            return;
        }
        for (var pass = 1; run.Suggestions.Any(s => s.Pass >= pass); pass++)
        {
            if (FollowOnsViewModel.At(run, pass, decided, unticked) is not { } followOns)
            {
                continue;
            }
            if (!await askFollowOns.Handle(followOns).ConfigureAwait(true) || disposed())
            {
                return;
            }
            decided.UnionWith(followOns.Groups.Select(g => g.Group));
            if (followOns.Unticked.Any())
            {
                unfollowed.UnionWith(followOns.Unticked);
                if (await RunOnceAsync(open, count, Records, ask with { Unfollow = unfollowed }, again, allRecords).ConfigureAwait(true) is not { } rerun)
                {
                    return;
                }
                run = rerun;
            }
        }
        // asked before the change, as coverage keeps its problems for the project as it stands
        var (problems, seen) = await Task.Run(() => (
            Problems: records!.SelectMany(r => (open.Modlist.Coverage?.Problems(r) ?? []).Select(p => (Record: r.FormKey, Problem: p))).ToList(),
            Seen: records!.DistinctBy(r => r.FormKey).ToDictionary(r => r.FormKey, r => (Type: r.RecordType, Name: r.Name ?? r.EditorId ?? r.FormKey.ToString())))).ConfigureAwait(true);
        string Named(FormKey record) => named(record) ?? (seen.TryGetValue(record, out var own) ? own.Name : record.ToString());
        if (RecipeRuns.Actions([run]) is var accepting && (accepting.Count > 0 || again is not null))
        {
            await into(new GeneratedStep(type.Name, asked.Target.Target, new LayerRun(type.Id, type.Version, LayerRun.Kept(type.Values), DateTimeOffset.Now) { Inputs = run.Inputs, AllRecords = allRecords, Unfollowed = unfollowed }, accepting))
                .ConfigureAwait(true);
        }
        var clashing = run.Suggestions.Where(s => s.Clash is not null && string.CompareOrdinal(s.Trait.QualifiedName, s.Clash) < 0)
            .SelectMany(s => s.Records.Select(r => (Record: r, Line: Formats.Format(Formats.SuggestionsLeftClashing, Named(r), s.Trait.Trait.Info.DisplayName,
                open.Patchers.FindTrait(s.Clash!)?.Trait.Info.DisplayName ?? s.Clash))))
            .ToArray();
        var changed = RecipeRuns.Changed(run);
        var result = new RecipeRunResult(
            type.Name,
            [.. seen.GroupBy(t => t.Value.Type, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.CurrentCulture).Select(g => new RecipeRunCount(g.Key, g.Count(t => changed.Contains(t.Key)), g.Count()))],
            run.Made.OfType<CreateRecord>().Count(),
            [.. clashing.Select(c => c.Line)],
            [.. problems.Select(p => Punctuation.Labeled(Named(p.Record), ProblemText.Of(p.Problem)))]);
        log.RecipeRan(type.Name, result.Changed, result.Asked, result.Made, result.Clashes.Count, result.Problems.Count);
        if (await showResult.Handle(result).ConfigureAwait(true) && clashing.Length > 0)
        {
            await change((s, p) => s.Do([new SetFlag(FlagKind.Suspect, [.. clashing.Select(c => c.Record).Distinct()])], p)).ConfigureAwait(true);
        }
    }

    // one run, showing how far it is with a way to stop it; null when stopped or the project closed
    private async Task<RecipeRun?> RunOnceAsync(
        ProjectSession open, int count, Func<IReadOnlyList<IRecordContext>> records, SuggestionAsk ask, string? again, bool allRecords)
    {
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var (shown, finished) = (-1, false);
        // shown about once a percent; records finish on many threads, so a count can arrive after a larger one or after the run
        var step = Math.Max(1, count / 100);
        void Show(int done)
        {
            if (!finished && !disposed() && (shown < 0 || done >= shown + step || (done == count && done > shown)))
            {
                shown = done;
                working.OnNext(new BusyWork(Formats.Format(Formats.ApplyingSuggestions, done, count), (double)done / count, stop, Timed: true));
            }
        }
        Show(0);
        var progress = new Progress<int>(Show);
        try
        {
            var run = await Task.Run(() =>
            {
                var run = open.RunRecipes(records(), ask, progress, again, cancel.Token);
                return allRecords ? run with { Inputs = run.Inputs with { LoadOrder = open.LoadOrderInputs().LoadOrder } } : run;
            }, cancel.Token).ConfigureAwait(true);
            return disposed() ? null : run;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        finally
        {
            finished = true;
            if (!disposed())
            {
                working.OnNext(null);
            }
        }
    }
}
