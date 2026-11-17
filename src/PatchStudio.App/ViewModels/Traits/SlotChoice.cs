// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <summary>A biped slot none of the selected armors hold, to add.</summary>
/// <param name="Slot">The slot's number.</param>
/// <param name="Label">Its number and what it is for.</param>
internal sealed record SlotChoice(int Slot, string Label);
