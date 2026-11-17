// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <param name="Slot">The biped slot's number.</param>
/// <param name="Held">Whether the selected armors are to hold it.</param>
internal sealed record SlotChange(int Slot, bool Held);
