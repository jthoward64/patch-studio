// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

/// <summary>A game's numeric fields.</summary>
internal sealed class FieldTable : AccessTable<RecordField, double?, double>
{
    /// <summary>Starts the fields of one record type; every field is added before the table is first asked.</summary>
    public new FieldMembers<TGetter, TSetter> Of<TGetter, TSetter>()
        where TGetter : class, IMajorRecordGetter
        where TSetter : class, TGetter, IMajorRecord => new(base.Of<TGetter, TSetter>());
}
