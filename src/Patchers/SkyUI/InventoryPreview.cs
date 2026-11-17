// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>The inventory columns SkyUI fills for an item, following <c>InventoryDataSetter.as</c>.</summary>
internal sealed class InventoryPreview(IModlistContext modlist) : IRecordPreview
{
    public PreviewInfo Info { get; } = new("SkyUI", "How SkyUI's inventory lists the item: weight class, slot or weapon type, and material.");

    public IReadOnlyList<PreviewRow> Show(IRecordContext record, EffectiveRecord effective)
    {
        var keywords = effective.Keywords
            .Select(k => k switch
            {
                KeywordForm form => modlist.KeywordEditorId(form.FormKey),
                RuntimeKeyword runtime => runtime.EditorId,
                _ => null,
            })
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        return record.Record switch
        {
            IArmorGetter armor => [.. ArmorColumns.Of(armor, record.FormKey.ID, keywords), Materials.Of(keywords)],
            IWeaponGetter weapon => [WeaponColumns.Of(weapon, record.FormKey.ID, keywords), Materials.Of(keywords)],
            _ => [],
        };
    }
}
