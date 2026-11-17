// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.OutfitKeywords;

internal sealed class SuggestRecipe(Suggestions suggestions) : IRecipe
{
    public RecipeInfo Info { get; } = new(
        "suggest",
        "Suggested outfit keywords",
        "Outfit Keyword Tagger's suggestions from the name, the keywords already there and the armor type");

    public IEnumerable<string> TraitsFor(IRecordContext record) =>
        record.RecordType == "Armor" ? suggestions.For(record).Select(k => k.Trait) : [];
}
