// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Adds an item to a leveled list, container, outfit or NPC inventory.</summary>
/// <param name="Item">What is added.</param>
/// <param name="Level">The level at which a leveled list offers it; ignored elsewhere.</param>
/// <param name="Count">How many.</param>
/// <param name="Once">Nothing is added when the record already holds the item.</param>
/// <param name="ChanceNone">The chance in percent that a Fallout 4 leveled list's entry gives nothing; 0 elsewhere.</param>
public sealed record DistributeItem(FormKey Item, short Level = 1, short Count = 1, bool Once = false, byte ChanceNone = 0) : Change;

/// <summary>Takes an item's entries out of a leveled list: every one whose level and count lie within the bounds given, both inclusive.</summary>
/// <param name="Item">The item.</param>
/// <param name="MinLevel">The lowest level taken; null for no bound.</param>
/// <param name="MaxLevel">The highest level taken; null for no bound.</param>
/// <param name="MinCount">The lowest count taken; null for no bound.</param>
/// <param name="MaxCount">The highest count taken; null for no bound.</param>
public sealed record RemoveItem(FormKey Item, int? MinLevel = null, int? MaxLevel = null, int? MinCount = null, int? MaxCount = null) : Change
{
    /// <summary>Whether it takes an entry out.</summary>
    public bool Takes(FormKey item, int level, int count) =>
        item == Item && level >= (MinLevel ?? int.MinValue) && level <= (MaxLevel ?? int.MaxValue) && count >= (MinCount ?? int.MinValue) && count <= (MaxCount ?? int.MaxValue);
}

/// <summary>Takes every entry out of a leveled list.</summary>
public sealed record ClearItems : Change;

/// <summary>Adds a form to a form list.</summary>
/// <param name="Item">The form added.</param>
/// <param name="Pair">The other half of a pair added together, such as a seed and the plant it grows: neither is added when either is already in its list.</param>
public sealed record AddToFormList(FormKey Item, FormListEntry? Pair = null) : Change;

/// <param name="List">The form list.</param>
/// <param name="Item">The form in it.</param>
public sealed record FormListEntry(FormKey List, FormKey Item);
