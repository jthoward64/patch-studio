// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tests.Projects;

internal static class Actions
{
    /// <summary>Compares actions by what they say, as gestures' record lists compare by reference; rule actions compare by value.</summary>
    public static IEqualityComparer<ProjectAction> Comparer { get; } = EqualityComparer<ProjectAction>.Create(
        (a, b) => a is not null && b is not null && (a.Equals(b) || Text(a) == Text(b)),
        a => a.GetType().GetHashCode());

    /// <summary>The rule applying a Trait to one record records.</summary>
    public static AddRule Applied(string trait, FormKey record, string? recipe = null) => new(new Rule(new FormIs(record), [new HasTrait(trait, recipe)]));

    /// <summary>The rule dismissing a suggestion for one record records.</summary>
    public static AddRule Dismissed(string trait, FormKey record) => new(new Rule(new FormIs(record), [new SuppressSuggestion(trait)]));

    private static string Text(ProjectAction action) => action switch
    {
        ApplyTrait a => $"apply {a.Trait} {a.Recipe} {string.Join(",", a.Records)}",
        RemoveTrait a => $"remove {a.Trait} {string.Join(",", a.Records)}",
        ApplyRecipe a => $"recipe {a.Recipe} {string.Join(",", a.Records)}",
        DismissSuggestion a => $"dismiss {a.Recipe} {a.Trait} {string.Join(",", a.Records)}",
        SetFlag a => $"flag {a.Flag} {string.Join(",", a.Records)}",
        _ => action.ToString(),
    };
}
