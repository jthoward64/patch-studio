// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What asking Recipes about records comes to.</summary>
/// <param name="Suggestions">What they suggest that the records lack; those that clash are not applied.</param>
/// <param name="Removed">Replaced Traits the project applied that were not suggested again, each with its record.</param>
/// <param name="Unkeyworded">Keywords a record's plugin or a runtime framework gives for replaced Traits that were not suggested again.</param>
/// <param name="Restored">Keywords a record's plugin or a runtime framework gives for replaced Traits picked again, which the project's own rules took off.</param>
/// <param name="Made">The Edits Recipes made on records themselves, as the user's own, each in place of the user's Edit to the same part.</param>
public sealed record RecipeRun(
    IReadOnlyList<SuggestionState> Suggestions, IReadOnlyList<(string Trait, FormKey Record)> Removed, IReadOnlyList<(KeywordRef Keyword, FormKey Record)> Unkeyworded,
    IReadOnlyList<(KeywordRef Keyword, FormKey Record)> Restored, IReadOnlyList<ProjectAction> Made)
{
    /// <summary>What the Recipes read, each record asked about with what reading it took; none when nothing recorded them.</summary>
    public RunInputs Inputs { get; init; } = RunInputs.None;
}
