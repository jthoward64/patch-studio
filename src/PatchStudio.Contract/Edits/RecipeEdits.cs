// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Makes a recipe take so many of an item: its entries of the item become one with that count, added last where it took none.</summary>
/// <param name="Item">The item.</param>
/// <param name="Count">How many.</param>
public sealed record SetIngredient(FormKey Item, int Count) : Change;

/// <summary>Takes an item out of what a recipe takes.</summary>
/// <param name="Item">The item.</param>
public sealed record RemoveIngredient(FormKey Item) : Change;
