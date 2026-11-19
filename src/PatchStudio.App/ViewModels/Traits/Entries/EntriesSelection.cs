// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>What the Entries section shows for the selected records.</summary>
/// <param name="Npcs">Each selected NPC with its entries; empty when none is an NPC.</param>
/// <param name="FormName">A form's name, for every form the entries and outfits name.</param>
/// <param name="TraitName">A Trait's name from its qualified name.</param>
/// <param name="Choices">What can be added, by kind.</param>
/// <param name="Outfits">The outfits an outfit link can hold.</param>
internal sealed record EntriesSelection(
    IReadOnlyList<(IRecordContext Record, NpcEntries Entries)> Npcs, Func<FormKey, string> FormName, Func<string, string> TraitName,
    IReadOnlyDictionary<NpcEntryKind, IReadOnlyList<LinkChoice>> Choices, IReadOnlyList<LinkChoice> Outfits)
{
    public static EntriesSelection None { get; } = new([], form => form.ToString(), name => name, new Dictionary<NpcEntryKind, IReadOnlyList<LinkChoice>>(), []);
}
