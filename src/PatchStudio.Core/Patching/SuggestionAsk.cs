// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Patching;

/// <summary>Which Recipes to ask about records, and how: the always-on suggestions, or a run the user starts.</summary>
/// <param name="Recipes">The Recipes asked.</param>
/// <param name="Running">Whether the user runs them, so they also suggest what they are less sure of.</param>
/// <param name="Sex">Whose meshes to measure; null for both.</param>
/// <param name="Passes">How many times Recipes are asked, each later time with what they suggested assumed applied; 1 for no follow-ons.</param>
/// <param name="Skip">Trait groups (<see cref="SessionTrait.Group"/>) none of whose Traits is suggested for a record already having one.</param>
/// <param name="Replace">Qualified names of Traits a record is asked about as if it lacked them, to be taken off unless suggested again.</param>
public sealed record SuggestionAsk(
    IReadOnlyList<SessionRecipe> Recipes, bool Running = false, MaleFemaleGender? Sex = null, int Passes = SuggestionStates.Passes,
    IReadOnlySet<string>? Skip = null, IReadOnlySet<string>? Replace = null)
{
    /// <summary>The always-on suggestions of every patcher the user has not quietened.</summary>
    public static SuggestionAsk Shown(PatcherSessions sessions) => new([.. sessions.SuggestingRecipes]);

    /// <summary>Trait groups to skip.</summary>
    public IReadOnlySet<string> Skipped => Skip ?? Empty;

    /// <summary>Traits replaced.</summary>
    public IReadOnlySet<string> Replaced => Replace ?? Empty;

    private static readonly IReadOnlySet<string> Empty = new HashSet<string>();
}
