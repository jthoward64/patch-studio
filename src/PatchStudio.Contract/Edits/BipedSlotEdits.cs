// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Gives an armor a biped slot, and its addons with it.</summary>
/// <param name="Target">The armor changed.</param>
/// <param name="Slot">The slot's number, 30 to 61.</param>
public sealed record AddBipedSlot(FormKey Target, int Slot) : Edit;

/// <summary>Takes a biped slot off an armor, and off its addons with it.</summary>
/// <param name="Target">The armor changed.</param>
/// <param name="Slot">The slot's number, 30 to 61.</param>
public sealed record RemoveBipedSlot(FormKey Target, int Slot) : Edit;
