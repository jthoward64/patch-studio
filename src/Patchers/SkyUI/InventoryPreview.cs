// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>The inventory columns SkyUI fills for an item, following <c>InventoryDataSetter.as</c>.</summary>
internal sealed class InventoryPreview(IModlistContext modlist) : IRecordPreview
{
    public PreviewInfo Info { get; } = new("SkyUI", InventoryEntry.RecordTypes, "How SkyUI's inventory lists the item: weight class, slot or weapon type, and material.");

    public IReadOnlyList<PreviewRow> Show(IRecordContext record, EffectiveRecord effective) =>
        InventoryEntry.Of(record, effective, modlist) is { } entry ? [.. entry.Rows(), entry.IconRow()] : [];
}
