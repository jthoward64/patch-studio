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
/// <param name="showResult">Shows what a run did; true to flag the records whose suggestions clashed.</param>
/// <param name="remembered">What each type was last run with, kept as each runs.</param>
internal sealed class RecipeRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    Func<GeneratedStep, Task> generate,
    IObserver<BusyWork?> working,
    Func<bool> disposed,
    Interaction<RunRecipesViewModel, bool> askRunRecipes,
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
        IReadOnlyList<LayerTarget> targets =
            [new(Core.Export.EspWriter.Id, Strings.WriterPlugin), .. open.Patchers.Writers.Select(w => new LayerTarget(w.Info.Id, WriterText.Name(w.Info)))];
        var active = open.Project.Active;
        var asked = new RunRecipesViewModel(
            open.Patchers, rows.CountBy(r => r.Kind.Name).ToDictionary(), remembered.Of, targets, active is { Run: null } ? active.Target : null);
        if (await askRunRecipes.Handle(asked).ConfigureAwait(true))
        {
            if (asked.Selected.Settings.Count > 0)
            {
                remembered.Keep(asked.Selected.Id, asked.Selected.Values);
            }
            var names = rows.ToDictionary(r => r.Record.FormKey, r => r.Name);
            await RunAsync(
                rows.Count, s => [.. rows.GroupBy(r => r.Kind).SelectMany(g => s.Contexts(g.Key, g.Select(r => r.Record)))], r => names.GetValueOrDefault(r) ?? r.ToString(),
                asked, null, generate).ConfigureAwait(true);
        }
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
        var wanted = changedOnly ? await Task.Run(() => open.StalenessOf(layer).Records).ConfigureAwait(true) : [.. made.Inputs.Asked.Keys];
        if (wanted.Count == 0)
        {
            return;
        }
        var records = await Task.Run(() => open.Resolved(wanted)).ConfigureAwait(true);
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
        var only = changedOnly ? wanted.ToHashSet() : null;
        var names = records.ToDictionary(r => r.FormKey, r => r.Name ?? r.EditorId ?? r.FormKey.ToString());
        await RunAsync(
            records.Count, _ => records, r => names.GetValueOrDefault(r) ?? r.ToString(), asked, layer,
            step => change((s, p) => s.Rerun(layer, step, only, p))).ConfigureAwait(true);
    }

    /// <summary>
    /// Runs Recipes on the records and applies what they pick as one change, then shows what the run did, flagging the records whose picks clashed
    /// when asked to.
    /// </summary>
    /// <param name="count">How many records.</param>
    /// <param name="read">The records, of any types, read off the UI thread.</param>
    /// <param name="named">What a record is called in what the run says.</param>
    /// <param name="asked">The run as the dialog leaves it.</param>
    /// <param name="again">The generated layer run again; null for a new run.</param>
    /// <param name="into">Puts what the run gave into its layer.</param>
    private async Task RunAsync(
        int count, Func<ProjectSession, IReadOnlyList<IRecordContext>> read, Func<FormKey, string> named, RunRecipesViewModel asked, string? again,
        Func<GeneratedStep, Task> into)
    {
        var open = session()!;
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
        var type = asked.Selected;
        var log = Log.For(ProjectLog.Category);
        RecipeRun run;
        List<(FormKey Record, Problem Problem)> problems;
        Dictionary<FormKey, string> types;
        try
        {
            (run, problems, types) = await Task.Run(() =>
            {
                var records = read(open);
                log.RecipeRunning(type.Name, type.Id, type.Version, records.Select(r => r.RecordType), LayerRun.Kept(type.Values));
                var run = open.RunRecipes(records, asked.Ask(open.Patchers), progress, again, cancel.Token);
                // asked before the change, as coverage keeps its problems for the project as it stands
                List<(FormKey, Problem)> found = [.. records.SelectMany(r => (open.Modlist.Coverage?.Problems(r) ?? []).Select(p => (r.FormKey, p)))];
                return (run, found, records.DistinctBy(r => r.FormKey).ToDictionary(r => r.FormKey, r => r.RecordType));
            }, cancel.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            finished = true;
            if (!disposed())
            {
                working.OnNext(null);
            }
        }
        if (disposed())
        {
            return;
        }
        if (RecipeRuns.Actions([run]) is var accepting && (accepting.Count > 0 || again is not null))
        {
            await into(new GeneratedStep(type.Name, asked.Target.Target, new LayerRun(type.Id, type.Version, LayerRun.Kept(type.Values), DateTimeOffset.Now) { Inputs = run.Inputs }, accepting))
                .ConfigureAwait(true);
        }
        var clashing = run.Suggestions.Where(s => s.Clash is not null && string.CompareOrdinal(s.Trait.QualifiedName, s.Clash) < 0)
            .SelectMany(s => s.Records.Select(r => (Record: r, Line: Formats.Format(Formats.SuggestionsLeftClashing, named(r), s.Trait.Trait.Info.DisplayName,
                open.Patchers.FindTrait(s.Clash!)?.Trait.Info.DisplayName ?? s.Clash))))
            .ToArray();
        var changed = RecipeRuns.Changed(run);
        var result = new RecipeRunResult(
            type.Name,
            [.. types.GroupBy(t => t.Value, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.CurrentCulture).Select(g => new RecipeRunCount(g.Key, g.Count(t => changed.Contains(t.Key)), g.Count()))],
            run.Made.OfType<CreateRecord>().Count(),
            [.. clashing.Select(c => c.Line)],
            [.. problems.Select(p => Punctuation.Labeled(named(p.Record), ProblemText.Of(p.Problem)))]);
        log.RecipeRan(type.Name, result.Changed, result.Asked, result.Made, result.Clashes.Count, result.Problems.Count);
        if (await showResult.Handle(result).ConfigureAwait(true) && clashing.Length > 0)
        {
            await change((s, p) => s.Do([new SetFlag(FlagKind.Suspect, [.. clashing.Select(c => c.Record).Distinct()])], p)).ConfigureAwait(true);
        }
    }
}
