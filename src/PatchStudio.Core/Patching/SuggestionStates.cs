// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <param name="Recipe">The Recipe suggesting it.</param>
/// <param name="Trait">The suggested Trait.</param>
/// <param name="Records">The selected records it is suggested for.</param>
/// <param name="Reason">Why, for the first of those records.</param>
/// <param name="Sex">Whose meshes it was measured on; null when it does not depend on them.</param>
/// <param name="Pass">Which time Recipes were asked when it was suggested: 0 for the record as it stands, later for following from other suggestions.</param>
/// <param name="Clash">The qualified name of another suggested Trait of its exclusive group; null when none.</param>
/// <param name="Rule">The installed rule line that decided it, the same for each of the records; null when none did.</param>
/// <param name="Value">What it would be set to, the same for each of the records; null for a Trait taking no value.</param>
public sealed record SuggestionState(
    SessionRecipe Recipe, SessionTrait Trait, IReadOnlyList<FormKey> Records, string Reason, MaleFemaleGender? Sex = null, int Pass = 0, string? Clash = null,
    RuleSource? Rule = null, TraitValue? Value = null)
{
    /// <summary>The installed rule that decided it with its reason; null when none did.</summary>
    public RuleReason? Because => Rule is { } rule ? new RuleReason(rule, Reason) : null;

    /// <summary>Whether it is suggested by the record as it stands, rather than following from other suggestions.</summary>
    public bool Guess => Pass == 0;
}

public static class SuggestionStates
{
    /// <summary>How many times Recipes are asked again with what they suggested assumed applied.</summary>
    public const int Passes = 8;

    /// <summary>What each always-on Recipe suggests for the records, as <see cref="For(PatcherSessions, ReplayResult, IReadOnlyList{IRecordContext}, IModlistContext, SuggestionAsk, CancellationToken)"/>.</summary>
    public static IReadOnlyList<SuggestionState> For(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, CancellationToken cancel = default) =>
        For(sessions, replay, records, modlist, SuggestionAsk.Shown(sessions), cancel);

    /// <summary>What each Recipe asked suggests for the records, as <see cref="For(PatcherSessions, ReplayResult, IReadOnlyList{IRecordContext}, IModlistContext, SuggestionAsk, IProgress{int}?, CancellationToken)"/>.</summary>
    public static IReadOnlyList<SuggestionState> For(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, SuggestionAsk ask, CancellationToken cancel = default) =>
        For(sessions, replay, records, modlist, ask, null, cancel);

    /// <summary>
    /// What each Recipe asked suggests for the records and the user has neither accepted nor dismissed, together with what follows
    /// from accepting all of it.
    /// </summary>
    /// <remarks>
    /// A Trait already on a record, or whose exclusive group already has another applied or present there, is not suggested for it; so a
    /// later pass does not contradict what an earlier one assumed. Two Traits of one exclusive group suggested in the same pass are both
    /// flagged and neither is assumed. A fallback is left out where another of its exclusive group that is not one is suggested, or a
    /// fallback of its group was suggested a pass earlier, and is
    /// assumed only once nothing else follows and while it still stands; what followed from one that then gives way is worked out again
    /// without it.
    /// </remarks>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The Traits applied and suggestions dismissed.</param>
    /// <param name="records">The selected records, with runtime frameworks and the project's Edits applied, less any replaced.</param>
    /// <param name="modlist">The modlist as the Recipes see it, on <see cref="RecipeAsk.Modlist"/>; resolves the keywords suggested Traits add.</param>
    /// <param name="ask">Which Recipes, and how.</param>
    /// <param name="done">Told how many records are done each time one is, from the thread that did it.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static IReadOnlyList<SuggestionState> For(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, SuggestionAsk ask, IProgress<int>? done,
        CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var recipes = ask.Recipes;
        var groups = sessions.Traits.Where(t => t.Trait.Info.ExclusiveGroup is not null).ToLookup(t => t.Trait.Info.ExclusiveGroup!, StringComparer.Ordinal);
        var skipped = sessions.Traits.Where(t => ask.Skipped.Contains(t.Group)).ToLookup(t => t.Group, StringComparer.Ordinal);
        // a suggestion from the women's meshes and one from the men's are separate rows, as are those of different rule lines
        var byTrait = recipes.Select(_ => new Dictionary<(string Trait, MaleFemaleGender? Sex, int Pass, string? Clash, RuleSource? Rule, TraitValue? Value), (SessionTrait Trait, List<FormKey> Records, string Reason)>()).ToList();
        var finished = 0;
        foreach (var (record, found) in RecordsInParallel.Of(records, cancel).Select(r => (r, Finished(Suggest(sessions, groups, skipped, replay, ask, r, modlist, cancel)))))
        {
            foreach (var f in found)
            {
                var key = (f.Suggestion.Trait, f.Suggestion.Sex, f.Pass, f.Clash, f.Suggestion.Rule, f.Suggestion.Value);
                if (!byTrait[f.Recipe].TryGetValue(key, out var entry))
                {
                    byTrait[f.Recipe][key] = entry = (f.Trait, [], f.Suggestion.Reason);
                }
                entry.Records.Add(record.FormKey);
            }
        }
        return [.. recipes.SelectMany((recipe, i) => byTrait[i].Select(e => new SuggestionState(recipe, e.Value.Trait, e.Value.Records, e.Value.Reason, e.Key.Sex, e.Key.Pass, e.Key.Clash, e.Key.Rule, e.Key.Value)))];

        List<Found> Finished(List<Found> found)
        {
            done?.Report(Interlocked.Increment(ref finished));
            return found;
        }
    }

    /// <summary>The suggestions of Traits every record is suggested or already has, so records that disagree on a Trait show nothing of it.</summary>
    /// <param name="states">What is suggested for the records.</param>
    /// <param name="replay">The Traits applied.</param>
    /// <param name="records">The records the suggestions were made for, as given to <c>For</c>.</param>
    public static IReadOnlyList<SuggestionState> Shared(IReadOnlyList<SuggestionState> states, ReplayResult replay, IReadOnlyList<IRecordContext> records)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(replay);
        ArgumentNullException.ThrowIfNull(records);
        var shared = states.GroupBy(s => s.Trait.QualifiedName, StringComparer.Ordinal)
            .Where(g => Covers(g.First().Trait, [.. g.SelectMany(s => s.Records)]))
            .Select(g => g.Key)
            .ToHashSet(StringComparer.Ordinal);
        return [.. states.Where(s => shared.Contains(s.Trait.QualifiedName))];

        bool Covers(SessionTrait trait, HashSet<FormKey> suggested) => records.All(r =>
            suggested.Contains(r.FormKey) || (replay.Traits.GetValueOrDefault(r.FormKey)?.ContainsKey(trait.QualifiedName) ?? false) || Present(trait, r));
    }

    /// <summary>Accepts the suggestions but those that clash: one action per Recipe, Trait, value and rule line deciding it, for every record any is suggested for.</summary>
    /// <param name="states">Suggestions, such as those for several batches of records.</param>
    public static IReadOnlyList<ApplyTrait> Accepting(IEnumerable<SuggestionState> states) =>
        [
            .. states.Where(s => s.Clash is null)
                .GroupBy(s => (Recipe: s.Recipe.QualifiedName, Trait: s.Trait.QualifiedName, s.Because, s.Value))
                .Select(g => new ApplyTrait(g.Key.Trait, [.. g.SelectMany(s => s.Records).Distinct()], g.Key.Recipe, g.Key.Because, g.Key.Value)),
        ];

    // record by record, so the mesh shape readings one record's Recipes share is still cached when the next Recipe asks
    private static List<Found> Suggest(
        PatcherSessions sessions, ILookup<string, SessionTrait> groups, ILookup<string, SessionTrait> skipped, ReplayResult replay, SuggestionAsk ask,
        IRecordContext record, IModlistContext modlist, CancellationToken cancel)
    {
        var recipes = ask.Recipes;
        var applied = (replay.Traits.GetValueOrDefault(record.FormKey)?.Keys ?? []).Where(t => !ask.Replaced.Contains(t)).ToHashSet(StringComparer.Ordinal);
        var appliedGroups = applied.Select(a => sessions.FindTrait(a)?.Trait.Info.ExclusiveGroup).OfType<string>().ToHashSet(StringComparer.Ordinal);
        // judged on the record as it stands, so one Recipe's suggestions do not skip another's
        var had = skipped.Where(g => g.Any(t => applied.Contains(t.QualifiedName) || Present(t, record))).Select(g => g.Key).ToHashSet(StringComparer.Ordinal);
        var recipeAsk = new RecipeAsk(modlist, ask.DismissedFor(record.FormKey), ask.Running, ask.Sex)
        {
            Settings = ask.Picked,
            Replacing = ask.Replaced,
        };
        var asks = recipes.Select(r => Untrusted.Holds(static (r, t) => r.RecordTypes.Contains(t), r.Recipe, record.RecordType)).ToList();
        List<Found> found = [];
        var context = record;
        // once nothing else follows: what was found then, the fallbacks then assumed, and those that gave way after being assumed
        List<Found>? settled = null;
        HashSet<string> assumed = [with(StringComparer.Ordinal)], spent = [with(StringComparer.Ordinal)];
        for (var pass = 0; pass < Passes; pass++)
        {
            var before = found.Count;
            var guessed = found.Where(f => assumed.Contains(f.Trait.QualifiedName) && !Yields(f, found)).Select(f => f.Trait.Trait.Info.ExclusiveGroup).OfType<string>().ToHashSet(StringComparer.Ordinal);
            var asked = recipeAsk with { Assumed = context.Keywords.Except(record.Keywords).ToHashSet() };
            for (var i = 0; i < recipes.Count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                if (!asks[i])
                {
                    continue;
                }
                var suggested = Untrusted.Try(() => recipes[i].Recipe.Suggest(context, asked).ToList()) ?? [];
                foreach (var suggestion in suggested)
                {
                    if (sessions.FindTrait(suggestion.Trait)?.With(suggestion.Value) is { } trait && Settable(trait) && !applied.Contains(suggestion.Trait)
                        && (ask.Sex is null || suggestion.Sex is null || suggestion.Sex == ask.Sex)
                        && !had.Contains(trait.Group)
                        && !(pass > 0 && ask.Unfollowed.Contains(trait.Group))
                        && !(trait.Trait.Info.ExclusiveGroup is { } group && appliedGroups.Contains(group))
                        && !found.Any(f => f.Suggestion.Trait == suggestion.Trait && (f.Pass < pass || (f.Recipe == i && f.Suggestion.Sex == suggestion.Sex)))
                        && !(suggestion.Fallback && found.Any(f => f.Suggestion.Fallback && f.Pass < pass && f.Trait.Trait.Info.ExclusiveGroup is { } earlier && earlier == trait.Trait.Info.ExclusiveGroup))
                        && ((trait.Trait.Info.ExclusiveGroup is { } held && guessed.Contains(held)) || Replacing(ask, trait, context, found, pass) || !Held(trait, groups, context)))
                    {
                        found.Add(new Found(i, suggestion, trait, pass));
                    }
                }
            }
            var standing = found.Where(f => !Yields(f, found)).ToList();
            found = [.. found.Select(f => f with { Clash = ClashOf(f, standing) })];
            var gaveWay = found.Where(f => assumed.Contains(f.Trait.QualifiedName) && Yields(f, found)).Select(f => f.Trait).ToList();
            if (settled is not null && gaveWay.Count > 0 && found.Skip(settled.Count).Any(f => !gaveWay.Any(g => g.Trait.Info.ExclusiveGroup == f.Trait.Trait.Info.ExclusiveGroup)))
            {
                spent.UnionWith(gaveWay.Select(g => g.QualifiedName));
                found = [.. settled];
                assumed = Standing(found, spent);
            }
            else if (found.Count == before)
            {
                if (settled is not null || Standing(found, spent) is not { Count: > 0 } fallbacks)
                {
                    break;
                }
                settled = [.. found];
                assumed = fallbacks;
            }
            if (pass + 1 < Passes)
            {
                context = Assuming(sessions, record, found.Where(f => f.Clash is null && (!f.Suggestion.Fallback || assumed.Contains(f.Trait.QualifiedName)) && !Yields(f, found)).Select(f => f.Trait).DistinctBy(t => t.QualifiedName), modlist);
            }
        }
        return [.. found.Where(f => !Yields(f, found))];
    }

    // replaced but not by keywords, as a name tag, so the record still shows what the run replaces; and no earlier pass picked another of its group
    private static bool Replacing(SuggestionAsk ask, SessionTrait trait, IRecordContext context, List<Found> found, int pass) =>
        ask.Replaced.Contains(trait.QualifiedName)
        && !TraitKeywords.Added(trait, context).Any()
        && !found.Any(f => f.Pass < pass && f.Trait.Trait.Info.ExclusiveGroup is { } group && group == trait.Trait.Info.ExclusiveGroup);

    // fallbacks that stand and do not clash, less those that gave way once assumed
    private static HashSet<string> Standing(List<Found> found, HashSet<string> spent) =>
        found.Where(f => f.Suggestion.Fallback && f.Clash is null && !Yields(f, found) && !spent.Contains(f.Trait.QualifiedName)).Select(f => f.Trait.QualifiedName).ToHashSet(StringComparer.Ordinal);

    // a fallback gives way to a suggestion of its exclusive group that is not one
    private static bool Yields(Found found, List<Found> all) =>
        found.Suggestion.Fallback && found.Trait.Trait.Info.ExclusiveGroup is { } group
        && all.Any(o => !o.Suggestion.Fallback && o.Trait.Trait.Info.ExclusiveGroup == group);

    // the Trait, or another of its exclusive group, is on the record
    private static bool Held(SessionTrait trait, ILookup<string, SessionTrait> groups, IRecordContext context) =>
        (trait.Trait.Info.ExclusiveGroup is { } group ? groups[group] : [trait]).Any(t => Present(t, context));

    // a Trait taking a value is suggested only set to one it takes
    private static bool Settable(SessionTrait trait) => trait.Trait is not IValueTrait;

    private static bool Present(SessionTrait trait, IRecordContext context) => Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, context);

    private static string? ClashOf(Found found, List<Found> all) =>
        found.Trait.Trait.Info.ExclusiveGroup is { } group
            ? all.FirstOrDefault(o => o.Trait.QualifiedName != found.Trait.QualifiedName && o.Trait.Trait.Info.ExclusiveGroup == group)?.Trait.QualifiedName
            : null;

    // the record as it would be with the Traits applied
    private static EffectiveContext Assuming(PatcherSessions sessions, IRecordContext record, IEnumerable<SessionTrait> traits, IModlistContext modlist) =>
        EffectiveContext.Of(record, Untrusted.Try(() => sessions.Expand(record, traits).Edits.Select(e => e.Edit).ToList()) ?? [], modlist);

    private sealed record Found(int Recipe, Suggestion Suggestion, SessionTrait Trait, int Pass, string? Clash = null);
}
