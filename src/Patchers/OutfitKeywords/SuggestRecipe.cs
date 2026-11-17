// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.OutfitKeywords;

internal sealed class SuggestRecipe(Suggestions suggestions) : IRecipe
{
    private static readonly IReadOnlySet<string> NoneDismissed = new HashSet<string>();

    public RecipeInfo Info { get; } = new(
        "suggest",
        "Suggested outfit keywords",
        "Outfit Keyword Tagger's suggestions from the name, the keywords already there and the armor type");

    public IEnumerable<string> TraitsFor(IRecordContext record) => Suggest(record, NoneDismissed).Select(s => s.Trait);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, IReadOnlySet<string> dismissed) =>
        record.RecordType == "Armor" ? suggestions.For(record, dismissed).Select(s => new Suggestion(s.Keyword.Trait, s.Reason)) : [];
}
