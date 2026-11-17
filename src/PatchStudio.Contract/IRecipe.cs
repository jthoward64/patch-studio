// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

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

    /// <summary>The Traits the Recipe suggests for the record, each with why.</summary>
    /// <param name="record">The record with the project's Edits applied.</param>
    /// <param name="dismissed">Qualified names the user dismissed for this record; not offered, and suggesting nothing in turn.</param>
    IEnumerable<Suggestion> Suggest(IRecordContext record, IReadOnlySet<string> dismissed) =>
        TraitsFor(record).Where(t => !dismissed.Contains(t)).Select(t => new Suggestion(t, Info.DisplayName));
}

/// <param name="Trait">The suggested Trait's qualified name.</param>
/// <param name="Reason">Why, such as the word in the name or the keyword already there.</param>
/// <param name="Sex">Whose meshes it was measured on; null when it does not depend on them.</param>
public sealed record Suggestion(string Trait, string Reason, MaleFemaleGender? Sex = null);
