// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Gives an armor a biped slot, and its addons with it.</summary>
/// <param name="Slot">The slot's number, 30 to 61.</param>
public sealed record AddBipedSlot(int Slot) : Change;

/// <summary>Takes a biped slot off an armor, and off its addons with it.</summary>
/// <param name="Slot">The slot's number, 30 to 61.</param>
public sealed record RemoveBipedSlot(int Slot) : Change;
