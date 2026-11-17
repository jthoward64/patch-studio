// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <param name="Name">Unique within the patcher; qualified as <c>patcherId:name</c> elsewhere.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What the Recipe selects.</param>
public sealed record RecipeInfo(string Name, string DisplayName, string? Description = null);

/// <summary>Picks Traits for records automatically, as a preset or a rule.</summary>
public interface IRecipe
{
    /// <summary>Identity and description.</summary>
    RecipeInfo Info { get; }

    /// <returns>Qualified names (<c>patcherId:name</c>) of the Traits to apply to the record; any patcher's.</returns>
    IEnumerable<string> TraitsFor(IRecordContext record);
}
