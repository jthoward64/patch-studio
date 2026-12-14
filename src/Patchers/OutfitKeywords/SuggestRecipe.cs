// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

internal sealed class SuggestRecipe(Suggestions suggestions) : IRecipe
{
    public RecipeInfo Info { get; } = new(
        "suggest",
        Strings.SuggestName,
        Strings.SuggestDescription);

    public IReadOnlySet<string> RecordTypes => ItemTypes.Armor;

    public IReadOnlySet<string> Traits => suggestions.Traits;

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
        record.RecordType == "Armor" ? suggestions.For(record, ask.Dismissed, ask.Assumed).Select(s => new Suggestion(s.Keyword.Trait, s.Reason, Fallback: OutfitSections.Of(s.Keyword.Group.Name, s.Keyword.EditorId).ExclusiveGroup is not null)) : [];
}
