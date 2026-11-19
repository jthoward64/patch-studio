// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.CraftingCategories;

/// <summary>Where the crafting menu lists the item when a recipe creates it, as <c>CategoryManager::ProcessEntry</c> assigns it.</summary>
internal sealed class CraftingPreview(IModlistContext modlist, CategoryManager manager, IReadOnlyList<string> problems) : IRecordPreview
{
    private readonly InterfaceTranslations _translations = new(modlist);

    public PreviewInfo Info { get; } = new(
        "CraftingCategories",
        ItemTypes.Inventory,
        string.Join(' ', [Strings.PreviewDescription, .. problems]));

    public IReadOnlyList<PreviewRow> Show(EffectiveContext effective)
    {
        if (!ItemTypes.Inventory.Contains(effective.RecordType))
        {
            return [];
        }
        var keywords = effective.KeywordEditorIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var (section, sectionKeyword, category, categoryKeyword) = manager.Assign(keywords);
        var (sectionText, sectionSource) = Text(section.Label);
        var (categoryText, categorySource) = Text(category?.Label ?? CategoryManager.OtherLabel);
        return
        [
            new PreviewRow(Strings.RowSection, sectionText, Join(sectionKeyword ?? Strings.NoSectionKeyword, sectionSource)),
            new PreviewRow(Strings.RowCategory, categoryText, Join(categoryKeyword ?? Strings.NoCategoryKeyword, categorySource)),
            new PreviewRow(Strings.RowPriority, section.Priority.ToString(System.Globalization.CultureInfo.CurrentCulture)),
        ];
    }

    private (string Text, string? Source) Text(string label)
    {
        if (!label.StartsWith('$', StringComparison.Ordinal))
        {
            return (label, null);
        }
        var (text, source) = _translations.Translate(label);
        return (text, $"{label} {source}");
    }

    private static string Join(string first, string? second) => second is null ? first : $"{first}; {second}";
}
