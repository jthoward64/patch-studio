// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Makes one change a Complex Sorter action makes; it applies to nothing while the load order lacks the form the action names.</summary>
/// <param name="info">Identity and grouping.</param>
/// <param name="edit">The change.</param>
/// <param name="targets">Where the form it names is found.</param>
/// <param name="recordTypes">The record types it applies to.</param>
internal sealed class CsActionTrait(TraitInfo info, CsEdit edit, CsTargets targets, IReadOnlySet<string> recordTypes) : ITrait
{
    public TraitInfo Info => info;

    public bool AppliesTo(IRecordContext record) =>
        recordTypes.Contains(record.RecordType) && targets.Of(edit) is not null && (edit.Kind != CsEditKind.AttachParentSlot || record.AttachParentSlots is not null);

    public IReadOnlySet<string>? RecordTypes => recordTypes;

    public bool IsPresent(IRecordContext record) => targets.Of(edit) is { } target && edit.Kind switch
    {
        CsEditKind.Keyword => record.Keywords.Contains(target),
        CsEditKind.AttachParentSlot => record.AttachParentSlots?.Contains(target) == true,
        _ => record.Link(edit.Link!.Value) == target,
    };

    public IEnumerable<Edit> Expand(IRecordContext record) => targets.Of(edit) is { } target
        ? [new Edit(record.FormKey, edit.Kind switch
        {
            CsEditKind.Keyword => new AddKeyword(new KeywordForm(target)),
            CsEditKind.AttachParentSlot => new AddAttachParentSlot(target),
            _ => new SetLink(edit.Link!.Value, target),
        })]
        : [];
}
