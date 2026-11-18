// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="Recipe">The Recipe suggesting it.</param>
/// <param name="Trait">The suggested Trait.</param>
/// <param name="Records">The selected records it is suggested for.</param>
/// <param name="Reason">Why, for the first of those records.</param>
/// <param name="Sex">Whose meshes it was measured on; null when it does not depend on them.</param>
public sealed record SuggestionState(SessionRecipe Recipe, SessionTrait Trait, IReadOnlyList<FormKey> Records, string Reason, MaleFemaleGender? Sex = null);

public static class SuggestionStates
{
    /// <summary>What each suggesting Recipe suggests for the records and the user has neither accepted nor dismissed.</summary>
    /// <remarks>A Trait already on a record, or whose exclusive group already has another applied there, is not suggested for it.</remarks>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The Traits applied and suggestions dismissed.</param>
    /// <param name="records">The selected records, with runtime frameworks and the project's Edits applied.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static IReadOnlyList<SuggestionState> For(PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, CancellationToken cancel = default)
    {
        List<SessionRecipe> recipes = [.. sessions.SuggestingRecipes];
        // a suggestion from the women's meshes and one from the men's are separate rows
        var byTrait = recipes.Select(_ => new Dictionary<(string Trait, MaleFemaleGender? Sex), (SessionTrait Trait, List<FormKey> Records, string Reason)>()).ToList();
        foreach (var (record, found) in records.AsParallel().AsOrdered().WithCancellation(cancel).Select(r => (r, Suggest(sessions, replay, recipes, r, cancel))))
        {
            foreach (var (i, suggestion, trait) in found)
            {
                if (!byTrait[i].TryGetValue((suggestion.Trait, suggestion.Sex), out var entry))
                {
                    byTrait[i][(suggestion.Trait, suggestion.Sex)] = entry = (trait, [], suggestion.Reason);
                }
                entry.Records.Add(record.FormKey);
            }
        }
        return [.. recipes.SelectMany((recipe, i) => byTrait[i].Select(e => new SuggestionState(recipe, e.Value.Trait, e.Value.Records, e.Value.Reason, e.Key.Sex)))];
    }

    // record by record, so the coverage one record's Recipes share is still cached when the next Recipe asks
    private static List<(int Recipe, Suggestion Suggestion, SessionTrait Trait)> Suggest(PatcherSessions sessions, ReplayResult replay, List<SessionRecipe> recipes, IRecordContext record, CancellationToken cancel)
    {
        var applied = replay.Traits.GetValueOrDefault(record.FormKey) ?? new Dictionary<string, string?>();
        List<(int, Suggestion, SessionTrait)> found = [];
        for (var i = 0; i < recipes.Count; i++)
        {
            cancel.ThrowIfCancellationRequested();
            var suggested = Untrusted.Try(() => recipes[i].Recipe.Suggest(record, replay.DismissedFor(record.FormKey)).ToList()) ?? [];
            foreach (var suggestion in suggested)
            {
                if (sessions.FindTrait(suggestion.Trait) is { } trait && !applied.ContainsKey(suggestion.Trait)
                    && Untrusted.Try(() => trait.Trait.IsPresent(record) ? trait : null) is null
                    && !(trait.Trait.Info.ExclusiveGroup is { } group && applied.Keys.Any(a => sessions.FindTrait(a)?.Trait.Info.ExclusiveGroup == group)))
                {
                    found.Add((i, suggestion, trait));
                }
            }
        }
        return found;
    }
}
