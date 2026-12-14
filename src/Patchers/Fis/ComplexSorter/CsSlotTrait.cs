// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Gives a Fallout 4 weapon, armor or object mod one attach parent slot.</summary>
/// <param name="info">Identity and grouping.</param>
/// <param name="slot">The slot's attach point keyword.</param>
/// <param name="recordTypes">The record types it applies to.</param>
internal sealed class CsSlotTrait(TraitInfo info, FormKey slot, IReadOnlySet<string> recordTypes) : ITrait
{
    public TraitInfo Info => info;

    public bool AppliesTo(IRecordContext record) => recordTypes.Contains(record.RecordType) && record.AttachParentSlots is not null;

    public bool IsPresent(IRecordContext record) => record.AttachParentSlots?.Contains(slot) == true;

    public IEnumerable<Edit> Expand(IRecordContext record) => [new Edit(record.FormKey, new AddAttachParentSlot(slot))];
}
