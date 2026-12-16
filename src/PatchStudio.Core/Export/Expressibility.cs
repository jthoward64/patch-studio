// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>What a writer can write, for editing, refusal, retype and export alike.</summary>
public static class Expressibility
{
    /// <summary>Whether the writer can write the Edit on its record; a record the project creates exists only in a plugin a writer creates it in.</summary>
    public static bool Expressible(IWriter writer, Edit edit, IRecordContext record)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(edit);
        return (writer.Info.CreatesRecords || !ProjectRecords.Names(edit)) && Untrusted.Holds(static (w, p) => w.CanExpress(p.Edit, p.Record), writer, (Edit: edit, Record: record));
    }
}
