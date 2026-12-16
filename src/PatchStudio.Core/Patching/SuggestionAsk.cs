// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Patching;

/// <summary>Which Recipes to ask about records, and how: the always-on suggestions, or a run the user starts.</summary>
/// <param name="Recipes">The Recipes asked.</param>
/// <param name="Running">Whether the user runs them, so they also suggest what they are less sure of.</param>
/// <param name="Sex">Whose meshes to measure; null for both.</param>
/// <param name="Skip">Trait groups (<see cref="SessionTrait.Group"/>) none of whose Traits is suggested for a record already having one.</param>
/// <param name="Replace">Qualified names of Traits a record is asked about as if it lacked them, to be taken off unless suggested again.</param>
/// <param name="Settings">The values picked for the Recipes' settings, by id; their defaults when null.</param>
/// <param name="Unfollow">Trait groups (<see cref="SessionTrait.Group"/>) none of whose Traits is suggested by following on from other suggestions.</param>
public sealed record SuggestionAsk(
    IReadOnlyList<SessionRecipe> Recipes, bool Running = false, MaleFemaleGender? Sex = null, IReadOnlySet<string>? Skip = null, IReadOnlySet<string>? Replace = null,
    IReadOnlyDictionary<string, object>? Settings = null, IReadOnlySet<string>? Unfollow = null)
{
    /// <summary>The always-on suggestions of every patcher the user has not quietened.</summary>
    public static SuggestionAsk Shown(PatcherSessions sessions) => new([.. sessions.SuggestingRecipes]);

    /// <summary>Trait groups to skip.</summary>
    public IReadOnlySet<string> Skipped => Skip ?? Empty;

    /// <summary>Traits replaced.</summary>
    public IReadOnlySet<string> Replaced => Replace ?? Empty;

    /// <summary>Trait groups not followed on into.</summary>
    public IReadOnlySet<string> Unfollowed => Unfollow ?? Empty;

    /// <summary>The suggested Traits the user dismissed, per record; none are suggested for it.</summary>
    public IReadOnlyDictionary<Mutagen.Bethesda.Plugins.FormKey, IReadOnlySet<string>> Dismissed { get; init; } = new Dictionary<Mutagen.Bethesda.Plugins.FormKey, IReadOnlySet<string>>();

    /// <summary>The Traits dismissed for a record.</summary>
    public IReadOnlySet<string> DismissedFor(Mutagen.Bethesda.Plugins.FormKey record) => Dismissed.GetValueOrDefault(record) ?? Empty;

    /// <summary>The values picked for settings.</summary>
    public IReadOnlyDictionary<string, object> Picked => Settings ?? NoValues;

    private static readonly IReadOnlySet<string> Empty = new HashSet<string>();

    private static readonly IReadOnlyDictionary<string, object> NoValues = new Dictionary<string, object>();
}
