// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <summary>A biped slot some of the selected armors hold, as a chip.</summary>
/// <param name="Slot">The slot's number.</param>
/// <param name="Label">Its number and what it is for.</param>
/// <param name="IsPartial">Whether only some of the armors hold it.</param>
internal sealed record RecordSlotViewModel(int Slot, string Label, bool IsPartial)
{
    /// <summary>Takes the slot off every selected armor.</summary>
    public SlotChange Remove => new(Slot, false);

    /// <summary>Gives the slot to the selected armors that lack it.</summary>
    public SlotChange Fill => new(Slot, true);
}
