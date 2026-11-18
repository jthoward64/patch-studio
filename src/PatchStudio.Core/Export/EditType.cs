// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Export;

/// <summary>A kind of Edit on one type of record, which one format writes.</summary>
/// <param name="Kind">The Edit's Change type name; a record's name Edits share <see cref="Name"/>, so one format writes its whole name, and
/// field arithmetic shares <see cref="SetField"/>'s, so one format writes each field.</param>
/// <param name="RecordType">The target's record type.</param>
public sealed record EditType(string Kind, string RecordType)
{
    public const string Name = "Name";

    public static EditType Of(Edit edit, IRecordContext target) =>
        new(edit.Change switch
        {
            SetName or AddNameTag => Name,
            AddToField or MultiplyField => nameof(SetField),
            _ => edit.Change.GetType().Name,
        }, target.RecordType);
}
