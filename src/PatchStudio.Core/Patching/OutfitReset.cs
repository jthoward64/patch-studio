// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Takes records' outfit keywords back to what the load order and runtime frameworks give them.</summary>
public static class OutfitReset
{
    /// <returns>
    /// The records taken out of each enabled hand-made layer's rules naming few records that apply or take off any of the Traits, or add or remove any
    /// keyword they add, the rules' other changes kept, and the generated layers with such rules; rules over a filter or many records stay.
    /// </returns>
    /// <param name="session">The project's session.</param>
    /// <param name="project">The project as it stands.</param>
    /// <param name="records">The records.</param>
    /// <param name="traits">The Traits saying facts of outfits, by qualified name.</param>
    public static ClearedEdits Of(ProjectSession session, Project project, IReadOnlyList<IRecordContext> records, IReadOnlySet<string> traits)
    {
        var found = traits.Select(session.Patchers.FindTrait).OfType<SessionTrait>().ToList();
        var keywords = records.SelectMany(r => found.SelectMany(t => TraitKeywords.Added(t, r))).ToHashSet();
        bool Outfit(Change change) => change switch
        {
            HasTrait has => traits.Contains(has.Trait),
            NotTrait not => traits.Contains(not.Trait),
            AddKeyword add => keywords.Contains(add.Keyword),
            RemoveKeyword remove => keywords.Contains(remove.Keyword),
            _ => false,
        };
        return ProjectEdits.Clear(
            project, session.LayerOrder, [.. records.Select(r => r.FormKey)], Outfit, r => FormSets.Named(r.Filter)?.Forms is { Count: <= TraitGestures.Few });
    }
}
