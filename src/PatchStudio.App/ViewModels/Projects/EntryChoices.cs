// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What an NPC can be given of each kind of entry.</summary>
internal static class EntryChoices
{
    private static readonly Dictionary<NpcEntryKind, string[]> Types = new()
    {
        [NpcEntryKind.Faction] = ["Faction"],
        [NpcEntryKind.Perk] = ["Perk"],
        [NpcEntryKind.Spell] = ["Spell", "LeveledSpell", "Shout"],
        [NpcEntryKind.Item] = ["Armor", "Weapon", "Ammunition", "Book", "Ingestible", "Ingredient", "MiscItem", "SoulGem", "Key", "Scroll", "Light", "Holotape", "LeveledItem"],
    };

    // the merged choices of each first type's choices, kept while every type's are the same lists
    private static readonly ConditionalWeakTable<IReadOnlyList<LinkChoice>, Merged> Kept = [];

    /// <returns>The records of the types the game has for the kind, ordered by label; the same list while the types' records are.</returns>
    public static IReadOnlyList<LinkChoice> Of(ProjectSession session, NpcEntryKind kind)
    {
        IReadOnlyList<LinkChoice>[] parts =
            [.. Types[kind].Select(session.Records.FindKind).OfType<Core.Records.RecordKind>().Select(k => LinkChoices.Of(session.Catalog(k).Records))];
        if (parts is [var only])
        {
            return only;
        }
        if (parts.Length == 0)
        {
            return [];
        }
        if (Kept.TryGetValue(parts[0], out var kept) && kept.Parts.SequenceEqual(parts, ReferenceEqualityComparer.Instance))
        {
            return kept.Choices;
        }
        var merged = new Merged(parts, [.. parts.SelectMany(p => p).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]);
        Kept.AddOrUpdate(parts[0], merged);
        return merged.Choices;
    }

    private sealed record Merged(IReadOnlyList<LinkChoice>[] Parts, IReadOnlyList<LinkChoice> Choices);
}
