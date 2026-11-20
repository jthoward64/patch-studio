// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Asks Recipes about records and turns what they say into actions: the always-on suggestions accepted, or a run the user starts.</summary>
public static class RecipeRuns
{
    /// <summary>What the Recipes the ask names suggest, each record asked as if it lacked the Traits replaced; one it had is suggested for it no more.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The project's Edits, applied Traits and dismissed suggestions.</param>
    /// <param name="records">The records, as the load order leaves them.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    /// <param name="baseline">What runtime frameworks do to a record, before the project's Edits.</param>
    /// <param name="ask">Which Recipes, and how.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static RecipeRun Run(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        SuggestionAsk ask, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<SessionTrait> replaced = [.. ask.Replaced.Select(sessions.FindTrait).OfType<SessionTrait>()];
        var stripped = records.AsParallel().AsOrdered().WithCancellation(cancel).Select(r => Strip(sessions, r, replaced, replay, modlist, baseline)).ToList();
        var suggestions = SuggestionStates.For(sessions, replay, [.. stripped.Select(s => s.Context)], modlist, ask, cancel);
        var again = suggestions.SelectMany(s => s.Records.Select(r => (s.Trait.QualifiedName, r))).ToHashSet();
        var had = stripped.SelectMany(s => s.Applied.Concat(s.Given.Select(g => g.Trait)).Select(t => (t, s.Context.FormKey))).ToHashSet();
        return new RecipeRun(
            [.. suggestions.Select(s => s with { Records = [.. s.Records.Where(r => !had.Contains((s.Trait.QualifiedName, r)))] }).Where(s => s.Records.Count > 0)],
            [.. stripped.SelectMany(s => s.Applied.Where(t => !again.Contains((t, s.Context.FormKey))).Select(t => (t, s.Context.FormKey)))],
            [.. stripped.SelectMany(s => s.Given.Where(g => !again.Contains((g.Trait, s.Context.FormKey))).SelectMany(g => g.Keywords).Distinct().Select(k => (k, s.Context.FormKey)))],
            [.. stripped.SelectMany(s => s.Kept)]);
    }

    /// <summary>The actions applying runs: replaced Traits and plugin keywords taken off, then what was suggested but clashes applied.</summary>
    /// <param name="runs">Runs, such as those for several batches of records.</param>
    public static IReadOnlyList<ProjectAction> Actions(IReadOnlyList<RecipeRun> runs) =>
    [
        .. runs.SelectMany(r => r.Removed).GroupBy(r => r.Trait, StringComparer.Ordinal).Select(g => new RemoveTrait(g.Key, [.. g.Select(r => r.Record)])),
        .. runs.SelectMany(r => r.Unkeyworded).GroupBy(r => r.Keyword)
            .Select(g => new AddRule(new Rule(FormSets.Filter([.. g.Select(r => r.Record)]), [new RemoveKeyword(g.Key)]))),
        .. SuggestionStates.Accepting(runs.SelectMany(r => r.Suggestions)),
    ];

    // the record as runtime frameworks and the project's Edits leave it, less the replaced Traits the project applies and the keywords its plugin gives for them
    private static Stripped Strip(
        PatcherSessions sessions, IRecordContext record, List<SessionTrait> replaced, ReplayResult replay, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline)
    {
        var runtime = baseline(record).ToList();
        var edits = replay.EditsOn[record.FormKey];
        var traits = replaced.Where(t => Untrusted.Holds(static (t, r) => t.AppliesTo(r), t.Trait, record)).ToList();
        if (traits.Count == 0)
        {
            return new Stripped(EffectiveContext.Of(record, runtime.Concat(edits).Select(e => e.Edit), modlist), [], [], []);
        }
        var on = replay.Traits.GetValueOrDefault(record.FormKey) ?? new Dictionary<string, string?>();
        List<string> applied = [.. traits.Select(t => t.QualifiedName).Where(on.ContainsKey)];
        var names = traits.Select(t => t.QualifiedName).ToHashSet(StringComparer.Ordinal);
        List<(string Trait, IReadOnlyList<KeywordRef> Keywords)> given =
        [
            .. traits.Where(t => Present(t, record)).Select(t => (t.QualifiedName, Own(sessions, t, record, names))),
        ];
        var context = EffectiveContext.Of(
            record,
            [
                .. given.SelectMany(g => g.Keywords).Distinct().Select(k => new Edit(record.FormKey, new RemoveKeyword(k))),
                .. runtime.Select(e => e.Edit),
                .. edits.Where(e => e.Origin is not ProjectOrigin { Trait: { } t } || !names.Contains(t)).Select(e => e.Edit),
            ],
            modlist);
        var givenNames = given.Select(g => g.Trait).ToHashSet(StringComparer.Ordinal);
        List<FrameworkTrait> kept =
        [
            .. traits.Where(t => !givenNames.Contains(t.QualifiedName) && Present(t, context))
                .Select(t => new FrameworkTrait(record.FormKey, t, Frameworks(t, record, runtime))),
        ];
        return new Stripped(context, applied, given, kept);
    }

    // a runtime rule gives it where its own Edits are among the frameworks'
    private static List<string> Frameworks(SessionTrait trait, IRecordContext record, List<AppliedEdit> runtime)
    {
        var edits = Expanded(trait, record).ToHashSet();
        return [.. runtime.Where(e => edits.Contains(e.Edit)).Select(e => e.Origin).OfType<RuntimeOrigin>().Select(o => o.Framework).Distinct()];
    }

    // the keywords it adds, less those another Trait the record has and keeps adds too, such as one several need
    private static List<KeywordRef> Own(PatcherSessions sessions, SessionTrait trait, IRecordContext record, HashSet<string> replaced)
    {
        List<KeywordRef> adds = [.. Added(trait, record)];
        if (adds.Count < 2)
        {
            return adds;
        }
        var shared = sessions.Traits
            .Where(t => !replaced.Contains(t.QualifiedName) && Untrusted.Holds(static (t, r) => t.AppliesTo(r), t.Trait, record) && Present(t, record))
            .SelectMany(t => Added(t, record))
            .ToHashSet();
        return [.. adds.Where(k => !shared.Contains(k))];
    }

    private static IEnumerable<KeywordRef> Added(SessionTrait trait, IRecordContext record) => Expanded(trait, record).Select(e => e.Change).OfType<AddKeyword>().Select(a => a.Keyword);

    private static bool Present(SessionTrait trait, IRecordContext record) => Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, record);

    private static List<Edit> Expanded(SessionTrait trait, IRecordContext record) => Untrusted.Try(() => trait.Trait.Expand(record).ToList()) ?? [];

    private sealed record Stripped(
        EffectiveContext Context, IReadOnlyList<string> Applied, IReadOnlyList<(string Trait, IReadOnlyList<KeywordRef> Keywords)> Given, IReadOnlyList<FrameworkTrait> Kept);
}
