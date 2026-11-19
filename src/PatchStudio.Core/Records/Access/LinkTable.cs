// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

/// <summary>A game's links to other forms; an empty link reads as null and null empties it.</summary>
internal sealed class LinkTable : AccessTable<RecordLink, FormKey?, FormKey?>
{
    /// <summary>The form a link holds; null where the record's type has no such link or it is empty.</summary>
    public FormKey? Form(IMajorRecordGetter record, RecordLink link) => Get(record, link) is { IsNull: false } form ? form : null;
}
