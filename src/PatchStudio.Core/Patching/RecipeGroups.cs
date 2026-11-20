// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Patching;

/// <summary>The Trait groups Recipes set, and a run of them with a choice per group.</summary>
public static class RecipeGroups
{
    /// <returns>Each Trait group (<see cref="SessionTrait.Group"/>) with its full name, of the installed Traits the Recipes declare, in order of name.</returns>
    public static IReadOnlyList<(string Group, string Name)> Of(PatcherSessions sessions, IEnumerable<SessionRecipe> recipes) =>
        [.. Declared(sessions, recipes).GroupBy(t => t.Group, StringComparer.Ordinal).Select(g => (g.Key, g.First().GroupName)).OrderBy(g => g.GroupName, StringComparer.OrdinalIgnoreCase)];

    /// <summary>A run the user starts.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="recipes">The Recipes run.</param>
    /// <param name="choices">What to do with each group; a group left out is added to.</param>
    /// <param name="sex">Whose meshes to measure; null for both. A Trait also measured on the other sex's is not replaced.</param>
    /// <param name="followOns">Whether to go on asking with what was suggested assumed applied.</param>
    public static SuggestionAsk Run(
        PatcherSessions sessions, IReadOnlyList<SessionRecipe> recipes, IReadOnlyDictionary<string, GroupChoice> choices, MaleFemaleGender? sex, bool followOns) =>
        new(
            recipes,
            Running: true,
            sex,
            followOns ? SuggestionStates.Passes : 1,
            choices.Where(c => c.Value == GroupChoice.Skip).Select(c => c.Key).ToHashSet(StringComparer.Ordinal),
            Declared(sessions, recipes).Where(t => choices.GetValueOrDefault(t.Group) == GroupChoice.Replace && MeasuredOnly(recipes, t.QualifiedName, sex))
                .Select(t => t.QualifiedName).ToHashSet(StringComparer.Ordinal));

    // a Trait one of the Recipes measures on the meshes the run leaves unmeasured is kept, as nothing weighed it
    private static bool MeasuredOnly(IReadOnlyList<SessionRecipe> recipes, string trait, MaleFemaleGender? sex) =>
        sex is null || recipes.All(r => (Untrusted.Try(() => r.Recipe.Measured.GetValueOrDefault(trait)) ?? new HashSet<MaleFemaleGender>()).All(s => s == sex));

    private static IEnumerable<SessionTrait> Declared(PatcherSessions sessions, IEnumerable<SessionRecipe> recipes) =>
        recipes.SelectMany(r => Untrusted.Try(() => r.Recipe.Traits.ToList()) ?? []).Distinct(StringComparer.Ordinal).Select(sessions.FindTrait).OfType<SessionTrait>();
}
