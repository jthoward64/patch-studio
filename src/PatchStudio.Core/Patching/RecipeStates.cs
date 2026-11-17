// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="Recipe">The Recipe.</param>
/// <param name="Records">The selected records it would change.</param>
/// <param name="Traits">The installed Traits it would apply, by qualified name, across those records.</param>
public sealed record RecipeState(SessionRecipe Recipe, IReadOnlyList<FormKey> Records, IReadOnlyList<string> Traits);

public static class RecipeStates
{
    /// <summary>The Recipes that would apply a Trait not already applied to any of the records; a Recipe that throws is left out.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The Traits already applied.</param>
    /// <param name="records">The selected records, with the project's Edits applied.</param>
    public static IReadOnlyList<RecipeState> For(PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records)
    {
        var states = new List<RecipeState>();
        foreach (var recipe in sessions.Recipes)
        {
            var changed = new List<FormKey>();
            var traits = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var record in records)
            {
                var applied = replay.Traits.GetValueOrDefault(record.FormKey);
                var suggested = (Untrusted.Try(() => recipe.Recipe.TraitsFor(record).ToList()) ?? [])
                    .Where(t => sessions.FindTrait(t) is not null && !(applied?.ContainsKey(t) ?? false))
                    .ToList();
                if (suggested.Count > 0)
                {
                    changed.Add(record.FormKey);
                    traits.UnionWith(suggested);
                }
            }
            if (changed.Count > 0)
            {
                states.Add(new RecipeState(recipe, changed, [.. traits]));
            }
        }
        return states;
    }
}
