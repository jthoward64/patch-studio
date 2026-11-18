// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Traits;

/// <summary>An attach parent slot some of the selected records offer, as a chip.</summary>
/// <param name="Slot">The slot's keyword.</param>
/// <param name="Label">Its editor ID.</param>
/// <param name="IsPartial">Whether only some of the records offer it.</param>
internal sealed record RecordAttachSlotViewModel(FormKey Slot, string Label, bool IsPartial)
{
    /// <summary>Takes the slot off every selected record.</summary>
    public AttachSlotChange Remove => new(Slot, false);

    /// <summary>Gives the slot to the selected records that lack it.</summary>
    public AttachSlotChange Fill => new(Slot, true);
}
