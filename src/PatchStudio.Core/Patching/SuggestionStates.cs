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
/// <param name="Guess">Whether it is suggested by the record as it stands, rather than following from other suggestions.</param>
/// <param name="Clash">The qualified name of another suggested Trait of its exclusive group; null when none.</param>
public sealed record SuggestionState(
    SessionRecipe Recipe, SessionTrait Trait, IReadOnlyList<FormKey> Records, string Reason, MaleFemaleGender? Sex = null, bool Guess = true, string? Clash = null);

public static class SuggestionStates
{
    /// <summary>How many times Recipes are asked again with what they suggested assumed applied.</summary>
    public const int Passes = 8;

    /// <summary>
    /// What each suggesting Recipe suggests for the records and the user has neither accepted nor dismissed, together with what follows
    /// from accepting all of it.
    /// </summary>
    /// <remarks>
    /// A Trait already on a record, or whose exclusive group already has another applied or present there, is not suggested for it; so a
    /// later pass does not contradict what an earlier one assumed. Two Traits of one exclusive group suggested in the same pass are both
    /// flagged and neither is assumed.
    /// </remarks>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The Traits applied and suggestions dismissed.</param>
    /// <param name="records">The selected records, with runtime frameworks and the project's Edits applied.</param>
    /// <param name="modlist">Resolves the keywords suggested Traits add.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static IReadOnlyList<SuggestionState> For(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, CancellationToken cancel = default)
    {
        List<SessionRecipe> recipes = [.. sessions.SuggestingRecipes];
        var groups = sessions.Traits.Where(t => t.Trait.Info.ExclusiveGroup is not null).ToLookup(t => t.Trait.Info.ExclusiveGroup!, StringComparer.Ordinal);
        // a suggestion from the women's meshes and one from the men's are separate rows
        var byTrait = recipes.Select(_ => new Dictionary<(string Trait, MaleFemaleGender? Sex, bool Guess, string? Clash), (SessionTrait Trait, List<FormKey> Records, string Reason)>()).ToList();
        foreach (var (record, found) in records.AsParallel().AsOrdered().WithCancellation(cancel).Select(r => (r, Suggest(sessions, groups, replay, recipes, r, modlist, cancel))))
        {
            foreach (var f in found)
            {
                var key = (f.Suggestion.Trait, f.Suggestion.Sex, f.Guess, f.Clash);
                if (!byTrait[f.Recipe].TryGetValue(key, out var entry))
                {
                    byTrait[f.Recipe][key] = entry = (f.Trait, [], f.Suggestion.Reason);
                }
                entry.Records.Add(record.FormKey);
            }
        }
        return [.. recipes.SelectMany((recipe, i) => byTrait[i].Select(e => new SuggestionState(recipe, e.Value.Trait, e.Value.Records, e.Value.Reason, e.Key.Sex, e.Key.Guess, e.Key.Clash)))];
    }

    /// <summary>Accepts the suggestions but those that clash: one action per Recipe and Trait, for every record either is suggested for.</summary>
    /// <param name="states">Suggestions, such as those for several batches of records.</param>
    public static IReadOnlyList<ApplyTrait> Accepting(IEnumerable<SuggestionState> states) =>
        [
            .. states.Where(s => s.Clash is null)
                .GroupBy(s => (Recipe: s.Recipe.QualifiedName, Trait: s.Trait.QualifiedName))
                .Select(g => new ApplyTrait(g.Key.Trait, [.. g.SelectMany(s => s.Records).Distinct()], g.Key.Recipe)),
        ];

    // record by record, so the coverage one record's Recipes share is still cached when the next Recipe asks
    private static List<Found> Suggest(
        PatcherSessions sessions, ILookup<string, SessionTrait> groups, ReplayResult replay, List<SessionRecipe> recipes, IRecordContext record,
        IModlistContext modlist, CancellationToken cancel)
    {
        var applied = replay.Traits.GetValueOrDefault(record.FormKey) ?? new Dictionary<string, string?>();
        var appliedGroups = applied.Keys.Select(a => sessions.FindTrait(a)?.Trait.Info.ExclusiveGroup).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var dismissed = replay.DismissedFor(record.FormKey);
        List<Found> found = [];
        var context = record;
        for (var pass = 0; pass < Passes; pass++)
        {
            var before = found.Count;
            for (var i = 0; i < recipes.Count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                var suggested = Untrusted.Try(() => recipes[i].Recipe.Suggest(context, dismissed).ToList()) ?? [];
                foreach (var suggestion in suggested)
                {
                    if (sessions.FindTrait(suggestion.Trait) is { } trait && !applied.ContainsKey(suggestion.Trait)
                        && !(trait.Trait.Info.ExclusiveGroup is { } group && appliedGroups.Contains(group))
                        && !found.Any(f => f.Suggestion.Trait == suggestion.Trait && (f.Pass < pass || (f.Recipe == i && f.Suggestion.Sex == suggestion.Sex)))
                        && !Held(trait, groups, context))
                    {
                        found.Add(new Found(i, suggestion, trait, pass));
                    }
                }
            }
            if (found.Count == before)
            {
                break;
            }
            found = [.. found.Select(f => f with { Clash = ClashOf(f, found) })];
            if (pass + 1 < Passes)
            {
                context = Assuming(sessions, record, found.Where(f => f.Clash is null).Select(f => f.Trait).DistinctBy(t => t.QualifiedName), modlist);
            }
        }
        return found;
    }

    // the Trait, or another of its exclusive group, is on the record
    private static bool Held(SessionTrait trait, ILookup<string, SessionTrait> groups, IRecordContext context) =>
        (trait.Trait.Info.ExclusiveGroup is { } group ? groups[group] : [trait]).Any(t => Untrusted.Holds(static (t, r) => t.IsPresent(r), t.Trait, context));

    private static string? ClashOf(Found found, List<Found> all) =>
        found.Trait.Trait.Info.ExclusiveGroup is { } group
            ? all.FirstOrDefault(o => o.Trait.QualifiedName != found.Trait.QualifiedName && o.Trait.Trait.Info.ExclusiveGroup == group)?.Trait.QualifiedName
            : null;

    // the record as it would be with the Traits applied
    private static EffectiveContext Assuming(PatcherSessions sessions, IRecordContext record, IEnumerable<SessionTrait> traits, IModlistContext modlist) =>
        EffectiveContext.Of(record, Untrusted.Try(() => sessions.Expand(record, traits).Select(e => e.Edit).ToList()) ?? [], modlist);

    private sealed record Found(int Recipe, Suggestion Suggestion, SessionTrait Trait, int Pass, string? Clash = null)
    {
        public bool Guess => Pass == 0;
    }
}
