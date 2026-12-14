// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>An item a recipe takes to make, and how many.</summary>
/// <param name="Item">The item.</param>
/// <param name="Count">How many.</param>
public sealed record RecordIngredient(FormKey Item, int Count);
