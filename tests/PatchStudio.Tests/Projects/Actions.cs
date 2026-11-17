// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Tests.Projects;

internal static class Actions
{
    /// <summary>Compares actions by what they say, as their record lists compare by reference.</summary>
    public static IEqualityComparer<ProjectAction> Comparer { get; } = EqualityComparer<ProjectAction>.Create(
        (a, b) => a is not null && b is not null && Text(a) == Text(b),
        a => Text(a).GetHashCode(StringComparison.Ordinal));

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
