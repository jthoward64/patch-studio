// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>What asking Recipes about records comes to.</summary>
/// <param name="Suggestions">What they suggest that the records lack; those that clash are not applied.</param>
/// <param name="Removed">Replaced Traits the project applied that were not suggested again, each with its record.</param>
/// <param name="Unkeyworded">Keywords a record's plugin gives for replaced Traits that were not suggested again.</param>
/// <param name="Restored">Keywords a record's plugin gives for replaced Traits picked again, which the project's own rules took off.</param>
/// <param name="Kept">Replaced Traits a runtime framework gives, left in place.</param>
public sealed record RecipeRun(
    IReadOnlyList<SuggestionState> Suggestions, IReadOnlyList<(string Trait, FormKey Record)> Removed, IReadOnlyList<(KeywordRef Keyword, FormKey Record)> Unkeyworded,
    IReadOnlyList<(KeywordRef Keyword, FormKey Record)> Restored, IReadOnlyList<FrameworkTrait> Kept);

/// <param name="Record">The record.</param>
/// <param name="Trait">The Trait it has.</param>
/// <param name="Frameworks">The runtime frameworks giving it; never none.</param>
public sealed record FrameworkTrait(FormKey Record, SessionTrait Trait, IReadOnlyList<string> Frameworks);
