// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>A kind of Recipe run the user picks: the host's Apply Suggestions, or a type Recipes declare.</summary>
/// <param name="Declared">The type as its first Recipe declares it; null for Apply Suggestions.</param>
/// <param name="Recipes">Its Recipes; for Apply Suggestions every Recipe, asked for its always-on suggestions.</param>
/// <param name="Picks">What the user ticks among <paramref name="Recipes"/>.</param>
public sealed record RecipeRunType(RecipeType? Declared, IReadOnlyList<SessionRecipe> Recipes, IReadOnlyList<RecipePick> Picks)
{
    /// <summary>The id of the host's Apply Suggestions.</summary>
    public const string SuggestionsId = "suggestions";

    /// <summary>Its id.</summary>
    public string Id => Declared?.Id ?? SuggestionsId;

    /// <summary>The versions of the patchers whose Recipes it runs, which a run keeps to tell when they change.</summary>
    public string Version =>
        string.Join(' ', Recipes.Select(r => r.Patcher).DistinctBy(p => p.Id).OrderBy(p => p.Id, StringComparer.Ordinal).Select(p => $"{p.Id}@{p.Version}"));

    /// <summary>Whether it runs its Recipes, so they suggest what they are less sure of; Apply Suggestions does not.</summary>
    public bool Running => Declared is not null;

    /// <summary>Its Recipes' settings the host can ask, each id once as the first Recipe declares it; none for Apply Suggestions.</summary>
    public IReadOnlyList<RecipeSetting> Settings =>
        field ??= Running
            ? [.. Recipes.SelectMany(r => Untrusted.Try(() => r.Recipe.Settings.ToList()) ?? []).Where(Askable).DistinctBy(s => s.Id, StringComparer.Ordinal)]
            : [];

    /// <summary>Whether a run measures meshes, so whose meshes is worth asking.</summary>
    public bool Measures => Running && Recipes.Any(r => Untrusted.Try(() => r.Recipe.Measured) is { Count: > 0 });

    /// <summary>Whether its Recipes suggest any Trait, so following on from what they pick is worth asking.</summary>
    public bool Suggests => Recipes.Any(r => Untrusted.Try(() => r.Recipe.Traits) is { Count: > 0 });

    /// <summary>Whether it suggests for records of a type.</summary>
    /// <param name="recordType">The type, as <see cref="IRecordContext.RecordType"/> names it.</param>
    public bool AppliesTo(string recordType) => Recipes.Any(r => Untrusted.Holds(static (r, t) => r.RecordTypes.Contains(t), r.Recipe, recordType));

    /// <summary>Apply Suggestions, then each declared type in order of name.</summary>
    /// <param name="sessions">The installed patchers.</param>
    public static IReadOnlyList<RecipeRunType> Of(PatcherSessions sessions)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        List<SessionRecipe> all = [.. sessions.Recipes];
        var suggestions = new RecipeRunType(
            null,
            all,
            [.. all.GroupBy(r => r.Patcher.Id, StringComparer.Ordinal).Select(g => new RecipePick(g.First().Patcher.Name, null, [.. g], !sessions.IsQuiet(g.Key)))]);
        var declared = all.Select(r => (Recipe: r, Type: Untrusted.Try(() => r.Recipe.Type))).Where(r => r.Type is not null && r.Type.Id != SuggestionsId)
            .GroupBy(r => r.Type!.Id, StringComparer.Ordinal)
            .Select(g => new RecipeRunType(g.First().Type, [.. g.Select(r => r.Recipe)], [.. g.Select(r => new RecipePick(r.Recipe.Recipe.Info.DisplayName, r.Recipe.Patcher.Name, [r.Recipe]))]))
            .OrderBy(t => t.Declared!.DisplayName, StringComparer.CurrentCultureIgnoreCase);
        return [suggestions, .. declared];
    }

    private static bool Askable(RecipeSetting setting) => setting is ToggleSetting or NumberSetting or TextSetting or ChoiceSetting { Choices.Count: > 0 } or TableSetting { Columns.Count: > 0 };

    /// <summary>A run of it.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="recipes">The Recipes ticked.</param>
    /// <param name="choices">What to do with each Trait group; a group left out is added to.</param>
    /// <param name="sex">Whose meshes to measure; null for both.</param>
    /// <param name="followOns">Whether to go on asking with what was suggested assumed applied.</param>
    /// <param name="settings">The values picked for <see cref="Settings"/>, by id.</param>
    public SuggestionAsk Ask(
        PatcherSessions sessions, IReadOnlyList<SessionRecipe> recipes, IReadOnlyDictionary<string, GroupChoice> choices, MaleFemaleGender? sex, bool followOns,
        IReadOnlyDictionary<string, object> settings) =>
        RecipeGroups.Run(sessions, recipes, choices, Measures ? sex : null, followOns) with { Running = Running, Settings = settings };
}
