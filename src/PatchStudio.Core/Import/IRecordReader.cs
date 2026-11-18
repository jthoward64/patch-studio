// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Import;

/// <summary>Reads what Edits change, from records whose shapes differ between games.</summary>
internal interface IRecordReader
{
    /// <summary>The field's value; null where the record type has no such field.</summary>
    double? Get(IMajorRecordGetter record, RecordField field);

    /// <summary>A leveled list's, container's, outfit's or NPC's entries; empty for other records.</summary>
    IReadOnlyList<(FormKey Item, short Level, short Count)> Contents(IMajorRecordGetter record);

    /// <summary>A form list's forms; empty for other records.</summary>
    IReadOnlyList<FormKey> FormListItems(IMajorRecordGetter record);

    /// <summary>An armor's or weapon's type, as <see cref="Records.ItemTypes"/> names it; null for other records.</summary>
    string? Type(IMajorRecordGetter record);

    /// <summary>An armor's addons; empty for other records.</summary>
    IReadOnlyList<FormKey> Addons(IMajorRecordGetter record);

    /// <summary>The races an armor addon is built for, its additional races included; empty for other records.</summary>
    IReadOnlySet<FormKey> Races(IMajorRecordGetter record);

    /// <summary>What the record is built from: an armor's addons, another item's model; null when it has none.</summary>
    string? Meshes(IMajorRecordGetter record);
}
