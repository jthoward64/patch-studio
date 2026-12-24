// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Adds an item to a leveled list, container, outfit or NPC inventory.</summary>
/// <param name="Item">What is added.</param>
/// <param name="Level">The level at which a leveled list offers it; ignored elsewhere.</param>
/// <param name="Count">How many; a leveled list's entry holds at most 32,767.</param>
/// <param name="Once">Nothing is added when the record already holds the item.</param>
/// <param name="ChanceNone">The chance in percent that a Fallout 4 leveled list's entry gives nothing; 0 elsewhere.</param>
public sealed record DistributeItem(FormKey Item, short Level = 1, int Count = 1, bool Once = false, byte ChanceNone = 0) : Change;

/// <summary>
/// Takes an item's entries out of a leveled list, container, outfit or NPC inventory: every one, or only the first, whose level and count lie within
/// the bounds given, both inclusive. An entry without a level or count, as in a container or outfit, passes no bound on it.
/// </summary>
/// <param name="Item">The item.</param>
/// <param name="MinLevel">The lowest level taken; null for no bound.</param>
/// <param name="MaxLevel">The highest level taken; null for no bound.</param>
/// <param name="MinCount">The lowest count taken; null for no bound.</param>
/// <param name="MaxCount">The highest count taken; null for no bound.</param>
/// <param name="First">Only the first entry passing is taken out.</param>
public sealed record RemoveItem(FormKey Item, int? MinLevel = null, int? MaxLevel = null, int? MinCount = null, int? MaxCount = null, bool First = false) : Change
{
    /// <summary>Whether it takes out an entry, given its level and count; null for one the record's entries lack.</summary>
    public bool Takes(FormKey item, int? level, int? count) => item == Item && Within(level, MinLevel, MaxLevel) && Within(count, MinCount, MaxCount);

    private static bool Within(int? value, int? min, int? max) =>
        value is { } v ? v >= (min ?? int.MinValue) && v <= (max ?? int.MaxValue) : min is null && max is null;
}

/// <summary>Takes every entry out of a leveled list, container, outfit or NPC inventory.</summary>
public sealed record ClearItems : Change;

/// <summary>Adds a form to a form list.</summary>
/// <param name="Item">The form added.</param>
/// <param name="Pair">The other half of a pair added together, such as a seed and the plant it grows: neither is added when either is already in its list.</param>
public sealed record AddToFormList(FormKey Item, FormListEntry? Pair = null) : Change;

/// <summary>Takes every occurrence of a form out of a form list.</summary>
/// <param name="Item">The form taken out.</param>
public sealed record RemoveFromFormList(FormKey Item) : Change;

/// <param name="List">The form list.</param>
/// <param name="Item">The form in it.</param>
public sealed record FormListEntry(FormKey List, FormKey Item);
