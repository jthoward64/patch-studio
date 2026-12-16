// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Asks Recipes about records and turns what they say into actions: the always-on suggestions accepted, or a run the user starts.</summary>
public static class RecipeRuns
{
    /// <summary>What the Recipes the ask names suggest, as <see cref="Run(PatcherSessions, ReplayResult, IReadOnlyList{IRecordContext}, IModlistContext, Func{IRecordContext, IEnumerable{AppliedEdit}}, SuggestionAsk, IProgress{int}?, RunRecords?, CancellationToken)"/>.</summary>
    public static RecipeRun Run(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        SuggestionAsk ask, CancellationToken cancel = default) =>
        Run(sessions, replay, records, modlist, baseline, ask, null, null, cancel);

    /// <summary>What the Recipes the ask names suggest, each record asked as if it lacked the Traits replaced; one it had is suggested for it no more.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The project's Edits, applied Traits and dismissed suggestions.</param>
    /// <param name="records">The records, as the load order leaves them.</param>
    /// <param name="modlist">The modlist as the Recipes see it, on <see cref="RecipeAsk.Modlist"/>; resolves keywords named by editor ID.</param>
    /// <param name="baseline">What runtime frameworks do to a record, before the project's Edits.</param>
    /// <param name="ask">Which Recipes, and how.</param>
    /// <param name="done">Told how many records the Recipes are done with each time they are done with one, from the thread that asked them.</param>
    /// <param name="made">Makes the records a run's Recipes ask for; null for none.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static RecipeRun Run(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        SuggestionAsk ask, IProgress<int>? done, RunRecords? made, CancellationToken cancel = default) =>
        Run(sessions, replay, records, modlist, baseline, ask, done, made, null, cancel);

    // recorder: gathers what the Recipes read through the modlist each ask hands them
    internal static RecipeRun Run(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        SuggestionAsk ask, IProgress<int>? done, RunRecords? made, InputRecorder? recorder, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<SessionTrait> replaced = [.. ask.Replaced.Select(sessions.FindTrait).OfType<SessionTrait>()];
        var stripped = RecordsInParallel.Of(records, cancel).Select(r => Strip(sessions, r, replaced, replay, modlist, baseline)).ToList();
        var suggestions = SuggestionStates.For(sessions, replay, [.. stripped.Select(s => s.Context)], modlist, ask, done, recorder, cancel);
        var again = suggestions.SelectMany(s => s.Records.Select(r => (s.Trait.QualifiedName, r))).ToHashSet();
        // a Trait the plugin or a framework gives counts as had where its keywords are on the record or only the project's own rules for records took them off
        var had = stripped.SelectMany(s => s.Applied.Concat(s.Given.Where(g => g.Off is not null).Select(g => g.Trait)).Select(t => (t, s.Context.FormKey))).ToHashSet();
        return new RecipeRun(
            [.. suggestions.Select(s => s with { Records = [.. s.Records.Where(r => !had.Contains((s.Trait.QualifiedName, r)))] }).Where(s => s.Records.Count > 0)],
            [.. stripped.SelectMany(s => s.Applied.Where(t => !again.Contains((t, s.Context.FormKey))).Select(t => (t, s.Context.FormKey)))],
            [.. stripped.SelectMany(s => s.Given.Where(g => !again.Contains((g.Trait, s.Context.FormKey))).SelectMany(g => g.On).Distinct().Select(k => (k, s.Context.FormKey)))],
            [.. stripped.SelectMany(s => s.Given.Where(g => again.Contains((g.Trait, s.Context.FormKey))).SelectMany(g => g.Off ?? []).Distinct().Select(k => (k, s.Context.FormKey)))],
            ask.Running ? Made(replay, [.. stripped.Select(s => s.Context)], modlist, ask, made, recorder, cancel) : []);
    }

    // the records made first, then each record's Edits on itself and on records made
    private static List<ProjectAction> Made(
        ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, SuggestionAsk ask, RunRecords? made, InputRecorder? recorder, CancellationToken cancel)
    {
        List<ProjectAction> edits =
        [
            .. RecordsInParallel.Of(records, cancel).SelectMany(record =>
            {
                var seen = recorder?.Asking(record, modlist) ?? modlist;
                var recipeAsk = new RecipeAsk(seen, replay.DismissedFor(record.FormKey), true, ask.Sex) { Settings = ask.Picked, Replacing = ask.Replaced, Records = made };
                List<Edit> found =
                [
                    .. ask.Recipes.Where(r => Untrusted.Holds(static (r, t) => r.RecordTypes.Contains(t), r.Recipe, record.RecordType))
                        .SelectMany(r => Untrusted.Try(() => r.Recipe.Edits(record, recipeAsk).Where(e => e.Target == record.FormKey || made?.Holds(e.Target) == true).ToList()) ?? []),
                ];
                return found.Select(e => (ProjectAction)new AddRule(e));
            }),
        ];
        return [.. made?.Created ?? [], .. edits];
    }

    /// <summary>
    /// The actions applying runs: replaced Traits and plugin keywords taken off, plugin keywords the project took off put back for Traits picked again,
    /// then what was suggested but clashes applied.
    /// </summary>
    /// <param name="runs">Runs, such as those for several batches of records.</param>
    public static IReadOnlyList<ProjectAction> Actions(IReadOnlyList<RecipeRun> runs) =>
    [
        .. runs.SelectMany(r => r.Removed).GroupBy(r => r.Trait, StringComparer.Ordinal).Select(g => new RemoveTrait(g.Key, [.. g.Select(r => r.Record)])),
        .. runs.SelectMany(r => r.Unkeyworded).GroupBy(r => r.Keyword)
            .Select(g => new AddRule(new Rule(FormSets.Filter([.. g.Select(r => r.Record)]), [new RemoveKeyword(g.Key)]))),
        .. runs.SelectMany(r => r.Restored).GroupBy(r => r.Keyword).Select(g => new RestoreKeyword(g.Key, [.. g.Select(r => r.Record)])),
        .. SuggestionStates.Accepting(runs.SelectMany(r => r.Suggestions)),
        .. runs.SelectMany(r => r.Made),
    ];

    /// <summary>The records applying the run changes, of those it was asked about; records it makes are not among them.</summary>
    public static IReadOnlySet<FormKey> Changed(RecipeRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return new HashSet<FormKey>(
        [
            .. SuggestionStates.Accepting(run.Suggestions).SelectMany(a => a.Records),
            .. run.Removed.Select(r => r.Record),
            .. run.Unkeyworded.Select(r => r.Record),
            .. run.Restored.Select(r => r.Record),
            .. run.Made.OfType<AddRule>().SelectMany(a => FormSets.Of(a.Rule.Filter) ?? []),
        ]);
    }

    // the record as runtime frameworks and the project's Edits leave it, less the replaced Traits the project applies and the keywords its plugin and frameworks give for them
    private static Stripped Strip(
        PatcherSessions sessions, IRecordContext record, List<SessionTrait> replaced, ReplayResult replay, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline)
    {
        var runtime = baseline(record).ToList();
        List<AppliedEdit> edits = [.. replay.AllOn[record.FormKey]];
        var traits = replaced.Where(t => Untrusted.Holds(static (t, r) => t.AppliesTo(r), t.Trait, record)).ToList();
        if (traits.Count == 0)
        {
            return new Stripped(EffectiveContext.Of(record, edits.Concat(runtime).Select(e => e.Edit), modlist), [], []);
        }
        var on = replay.Traits.GetValueOrDefault(record.FormKey) ?? new Dictionary<string, string?>();
        List<string> applied = [.. traits.Select(t => t.QualifiedName).Where(on.ContainsKey)];
        var names = traits.Select(t => t.QualifiedName).ToHashSet(StringComparer.Ordinal);
        var game = EffectiveContext.Of(record, runtime.Select(e => e.Edit), modlist);
        var full = EffectiveContext.Of(record, edits.Concat(runtime).Select(e => e.Edit), modlist);
        List<Given> given = [];
        foreach (var trait in traits.Where(t => TraitKeywords.Present(t, game)))
        {
            var own = Own(sessions, trait, game, names);
            List<KeywordRef> off = [.. own.Where(k => !TraitKeywords.Carries(full, k))];
            given.Add(new Given(trait.QualifiedName, [.. own.Except(off)], off.All(k => Liftable(k, edits)) ? off : null));
        }
        var context = EffectiveContext.Of(
            record,
            [
                .. given.SelectMany(g => g.On).Distinct().Select(k => new Edit(record.FormKey, new RemoveKeyword(k))),
                .. runtime.Select(e => e.Edit),
                .. edits.Where(e => e.Origin.Own() is not { Trait: { } t } || !names.Contains(t)).Select(e => e.Edit),
            ],
            modlist);
        return new Stripped(context, applied, given);
    }

    // only rules of the project's own naming records take it off, so taking the records out of them puts it back
    private static bool Liftable(KeywordRef keyword, List<AppliedEdit> edits) =>
        edits.Where(e => e.Edit.Change is RemoveKeyword removed && removed.Keyword == keyword).ToList() is { Count: > 0 } removers
        && removers.All(e => e.Origin.Own() is { ByHand: true } origin && FormSets.Of(origin.Rule.Filter) is not null);

    // the keywords it adds, less those another Trait the record has and keeps adds too, such as one several need
    private static List<KeywordRef> Own(PatcherSessions sessions, SessionTrait trait, IRecordContext record, HashSet<string> replaced)
    {
        List<KeywordRef> adds = [.. TraitKeywords.Added(trait, record)];
        if (adds.Count < 2)
        {
            return adds;
        }
        var shared = sessions.Traits
            .Where(t => !replaced.Contains(t.QualifiedName) && Untrusted.Holds(static (t, r) => t.AppliesTo(r), t.Trait, record) && TraitKeywords.Present(t, record))
            .SelectMany(t => TraitKeywords.Added(t, record))
            .ToHashSet();
        return [.. adds.Where(k => !shared.Contains(k))];
    }

    private sealed record Stripped(EffectiveContext Context, IReadOnlyList<string> Applied, IReadOnlyList<Given> Given);

    // a replaced Trait the plugin or a runtime framework gives: its keywords still on the record, and those the project took off; null when not only its own rules for records did
    private sealed record Given(string Trait, IReadOnlyList<KeywordRef> On, IReadOnlyList<KeywordRef>? Off);
}
