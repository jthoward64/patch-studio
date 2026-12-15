// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Runs a project's Recipes on records, with the dialogs that ask how and tell what the run left.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Applies a change to the project after those asked before it.</param>
/// <param name="generate">Puts what a run gave into a new generated layer: its name, target, run and actions.</param>
/// <param name="working">Where the run reports how far it is, and null once it ends.</param>
/// <param name="disposed">Whether the project has closed, so nothing more is shown.</param>
/// <param name="askRunRecipes">Asks which Recipes to run and how.</param>
/// <param name="askFlagClashes">Shows what was left out for clashing; true to flag those records.</param>
/// <param name="showNotice">Shows what a run left to know about.</param>
/// <param name="remembered">What each type was last run with, kept as each runs.</param>
internal sealed class RecipeRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    Func<string, string, LayerRun, IReadOnlyList<ProjectAction>, Task> generate,
    IObserver<BusyWork?> working,
    Func<bool> disposed,
    Interaction<RunRecipesViewModel, bool> askRunRecipes,
    Interaction<IReadOnlyList<string>, bool> askFlagClashes,
    Interaction<NoticeList, Unit> showNotice,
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
            await RunAsync(rows, asked).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Runs Recipes on the records and applies what they pick as one change, then offers to flag the records whose picks clashed and shows what
    /// the run left to know about.
    /// </summary>
    /// <param name="rows">The records, of any types.</param>
    /// <param name="asked">The run as the dialog leaves it.</param>
    public async Task RunAsync(IReadOnlyList<RecordRowViewModel> rows, RunRecipesViewModel asked)
    {
        if (rows.Count == 0)
        {
            return;
        }
        var open = session()!;
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var (shown, finished) = (-1, false);
        // shown about once a percent; records finish on many threads, so a count can arrive after a larger one or after the run
        var step = Math.Max(1, rows.Count / 100);
        void Show(int done)
        {
            if (!finished && !disposed() && (shown < 0 || done >= shown + step || (done == rows.Count && done > shown)))
            {
                shown = done;
                working.OnNext(new BusyWork(Formats.Format(Formats.ApplyingSuggestions, done, rows.Count), (double)done / rows.Count, stop, Timed: true));
            }
        }
        Show(0);
        var progress = new Progress<int>(Show);
        RecipeRun run;
        List<(FormKey Record, Problem Problem)> problems;
        try
        {
            (run, problems) = await Task.Run(() =>
            {
                List<IRecordContext> records = [.. rows.GroupBy(r => r.Kind).SelectMany(g => open.Contexts(g.Key, g.Select(r => r.Record)))];
                var run = open.RunRecipes(records, asked.Ask(open.Patchers), progress, cancel.Token);
                // asked before the change, as coverage keeps its problems for the project as it stands
                List<(FormKey, Problem)> found = [.. records.SelectMany(r => (open.Modlist.Coverage?.Problems(r) ?? []).Select(p => (r.FormKey, p)))];
                return (run, found);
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
        if (RecipeRuns.Actions([run]) is { Count: > 0 } accepting)
        {
            var type = asked.Selected;
            await generate(type.Name, asked.Target.Target, new LayerRun(type.Id, type.Version, LayerRun.Kept(type.Values), DateTimeOffset.Now), accepting).ConfigureAwait(true);
        }
        var names = rows.ToDictionary(r => r.Record.FormKey, r => r.Name);
        var clashing = run.Suggestions.Where(s => s.Clash is not null && string.CompareOrdinal(s.Trait.QualifiedName, s.Clash) < 0)
            .SelectMany(s => s.Records.Select(r => (Record: r, Line: Formats.Format(Formats.SuggestionsLeftClashing, names[r], s.Trait.Trait.Info.DisplayName,
                open.Patchers.FindTrait(s.Clash!)?.Trait.Info.DisplayName ?? s.Clash))))
            .ToArray();
        if (clashing.Length > 0 && await askFlagClashes.Handle([.. clashing.Select(c => c.Line)]).ConfigureAwait(true))
        {
            await change((s, p) => s.Do([new SetFlag(FlagKind.Suspect, [.. clashing.Select(c => c.Record).Distinct()])], p)).ConfigureAwait(true);
        }
        if (problems.Count > 0)
        {
            await showNotice.Handle(new NoticeList(
                Strings.SuggestionProblemsTitle, Strings.SuggestionProblemsIntro,
                [.. problems.Select(p => Punctuation.Labeled(names[p.Record], ProblemText.Of(p.Problem)))])).ConfigureAwait(true);
        }
    }
}
