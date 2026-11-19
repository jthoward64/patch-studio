// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Wheeler;

/// <summary>The icon Wheeler draws for an item, as <c>Texture::GetIconImage</c> picks it: its form's icon, then the first keyword icon it has.</summary>
internal sealed class WheelerPreview(CustomIcons icons) : IRecordPreview
{
    public PreviewInfo Info { get; } = new("Wheeler", ItemTypes.Inventory, Strings.FormatPreviewDescription(CustomIcons.Folder));

    public IReadOnlyList<PreviewRow> Show(EffectiveContext effective)
    {
        if (!ItemTypes.Inventory.Contains(effective.RecordType))
        {
            return [];
        }
        if (icons.Forms.TryGetValue(effective.FormKey, out var file))
        {
            return [new PreviewRow(Strings.RowIcon, file, Strings.ByFormId) { Icon = Icon(file) }];
        }
        // BGSKeywordForm::HasKeywordString compares editor IDs without case
        var keywords = effective.KeywordEditorIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (keyword, icon) in icons.Keywords)
        {
            if (keywords.Contains(keyword))
            {
                return [new PreviewRow(Strings.RowIcon, icon, Strings.FormatByKeyword(keyword)) { Icon = Icon(icon) }];
            }
        }
        return [new PreviewRow(Strings.RowIcon, Strings.OwnIcon, Strings.NoCustomIcon)];
    }

    private static PreviewIcon Icon(string file) => new($"{CustomIcons.Folder}/{file}");
}
