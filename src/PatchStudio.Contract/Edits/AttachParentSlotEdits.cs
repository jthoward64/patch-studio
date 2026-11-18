// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Gives a Fallout 4 weapon, armor or object mod an attach parent slot, where mods of that attach point can attach.</summary>
/// <param name="Slot">The slot's attach point keyword.</param>
public sealed record AddAttachParentSlot(FormKey Slot) : Change;

/// <summary>Takes an attach parent slot off a Fallout 4 weapon, armor or object mod.</summary>
/// <param name="Slot">The slot's attach point keyword.</param>
public sealed record RemoveAttachParentSlot(FormKey Slot) : Change;
