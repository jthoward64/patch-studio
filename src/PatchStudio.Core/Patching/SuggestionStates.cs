// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="Recipe">The Recipe suggesting it.</param>
/// <param name="Trait">The suggested Trait.</param>
/// <param name="Records">The selected records it is suggested for.</param>
/// <param name="Reason">Why, for the first of those records.</param>
public sealed record SuggestionState(SessionRecipe Recipe, SessionTrait Trait, IReadOnlyList<FormKey> Records, string Reason);

public static class SuggestionStates
{
    /// <summary>What each Recipe suggests for the records and the user has neither accepted nor dismissed.</summary>
    /// <remarks>A Trait already on a record, or whose exclusive group already has another applied there, is not suggested for it.</remarks>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The Traits applied and suggestions dismissed.</param>
    /// <param name="records">The selected records, with runtime frameworks and the project's Edits applied.</param>
    public static IReadOnlyList<SuggestionState> For(PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records)
    {
        var states = new List<SuggestionState>();
        foreach (var recipe in sessions.Recipes)
        {
            var byTrait = new Dictionary<string, (SessionTrait Trait, List<FormKey> Records, string Reason)>(StringComparer.Ordinal);
            foreach (var record in records)
            {
                var applied = replay.Traits.GetValueOrDefault(record.FormKey) ?? new Dictionary<string, string?>();
                var suggested = Untrusted.Try(() => recipe.Recipe.Suggest(record, replay.DismissedFor(record.FormKey)).ToList()) ?? [];
                foreach (var suggestion in suggested)
                {
                    if (sessions.FindTrait(suggestion.Trait) is not { } trait || applied.ContainsKey(suggestion.Trait)
                        || Untrusted.Try(() => trait.Trait.IsPresent(record) ? trait : null) is not null
                        || (trait.Trait.Info.ExclusiveGroup is { } group && applied.Keys.Any(a => sessions.FindTrait(a)?.Trait.Info.ExclusiveGroup == group)))
                    {
                        continue;
                    }
                    if (!byTrait.TryGetValue(suggestion.Trait, out var entry))
                    {
                        byTrait[suggestion.Trait] = entry = (trait, [], suggestion.Reason);
                    }
                    entry.Records.Add(record.FormKey);
                }
            }
            states.AddRange(byTrait.Values.Select(e => new SuggestionState(recipe, e.Trait, e.Records, e.Reason)));
        }
        return states;
    }
}
