// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Adds an item to a leveled list, container, outfit or NPC inventory.</summary>
/// <param name="Item">What is added.</param>
/// <param name="Level">The level at which a leveled list offers it; ignored elsewhere.</param>
/// <param name="Count">How many.</param>
public sealed record DistributeItem(FormKey Item, short Level = 1, short Count = 1) : Change;

/// <summary>Adds a form to a form list.</summary>
/// <param name="Item">The form added.</param>
/// <param name="Pair">The other half of a pair added together, such as a seed and the plant it grows: neither is added when either is already in its list.</param>
public sealed record AddToFormList(FormKey Item, FormListEntry? Pair = null) : Change;

/// <param name="List">The form list.</param>
/// <param name="Item">The form in it.</param>
public sealed record FormListEntry(FormKey List, FormKey Item);
