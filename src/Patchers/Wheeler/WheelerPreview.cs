// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Wheeler;

/// <summary>The icon Wheeler draws for an item, as <c>Texture::GetIconImage</c> picks it: its form's icon, then the first keyword icon it has.</summary>
internal sealed class WheelerPreview(IModlistContext modlist, CustomIcons icons) : IRecordPreview
{
    public PreviewInfo Info { get; } = new("Wheeler", $"The icon Wheeler's wheel shows for the item, from loose files in {CustomIcons.Folder}.");

    public IReadOnlyList<PreviewRow> Show(IRecordContext record, EffectiveRecord effective)
    {
        if (!ItemTypes.Inventory.Contains(record.RecordType))
        {
            return [];
        }
        if (icons.Forms.TryGetValue(record.FormKey, out var file))
        {
            return [new PreviewRow("Icon", file, "Its form ID")];
        }
        // BGSKeywordForm::HasKeywordString compares editor IDs without case
        var keywords = effective.Keywords
            .Select(k => k switch
            {
                KeywordForm form => modlist.KeywordEditorId(form.FormKey),
                RuntimeKeyword runtime => runtime.EditorId,
                _ => null,
            })
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (keyword, icon) in icons.Keywords)
        {
            if (keywords.Contains(keyword))
            {
                return [new PreviewRow("Icon", icon, $"{keyword}, the first keyword with an icon in Wheeler's order")];
            }
        }
        return [new PreviewRow("Icon", "Wheeler's own icon for its type", "No custom icon matches")];
    }
}
