// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Adds an item to a leveled list, container, outfit or NPC inventory.</summary>
/// <param name="Target">The list, container, outfit or NPC.</param>
/// <param name="Item">What is added.</param>
/// <param name="Level">The level at which a leveled list offers it; ignored elsewhere.</param>
/// <param name="Count">How many.</param>
public sealed record DistributeItem(FormKey Target, FormKey Item, short Level = 1, short Count = 1) : Edit;

/// <summary>Adds a form to a form list.</summary>
/// <param name="Target">The form list.</param>
/// <param name="Item">The form added.</param>
public sealed record AddToFormList(FormKey Target, FormKey Item) : Edit;
