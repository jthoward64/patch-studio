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
        string.Join(' ', ["Where SkyUI's crafting menu lists the item when a recipe creates it.", .. problems]));

    public IReadOnlyList<PreviewRow> Show(IRecordContext record, EffectiveRecord effective)
    {
        if (!ItemTypes.Inventory.Contains(record.RecordType))
        {
            return [];
        }
        var keywords = effective.Keywords
            .Select(k => k switch
            {
                KeywordForm form => modlist.KeywordEditorId(form.FormKey),
                RuntimeKeyword runtime => runtime.EditorId,
                _ => null,
            })
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var (section, sectionKeyword, category, categoryKeyword) = manager.Assign(keywords);
        var (sectionText, sectionSource) = Text(section.Label);
        var (categoryText, categorySource) = Text(category?.Label ?? CategoryManager.OtherLabel);
        return
        [
            new PreviewRow("Section", sectionText, Join(sectionKeyword ?? "No section keyword", sectionSource)),
            new PreviewRow("Category", categoryText, Join(categoryKeyword ?? "No category keyword in this section", categorySource)),
            new PreviewRow("Priority", section.Priority.ToString(System.Globalization.CultureInfo.InvariantCulture)),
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
