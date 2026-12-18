// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>How many other named items of an item's plugin share each of its <see cref="ItemWords.SeriesKeys"/>, over the load order's
/// winning item records, counted once when first asked.</summary>
public sealed class ItemSeries(IModlistContext modlist)
{
    private static readonly string[] Types =
    [
        "Armor", "Weapon", "Ammunition", "Book", "Ingestible", "Ingredient", "MiscItem", "SoulGem", "Key", "Scroll", "Light", "Holotape",
        "Component", "ObjectModification", "ArmorModification", "WeaponModification", "NpcModification",
    ];

    private readonly Lazy<Dictionary<(ModKey Plugin, int Key, string Value), int>> _counts = new(() =>
    {
        var counts = new Dictionary<(ModKey, int, string), int>();
        foreach (var type in Types)
        {
            foreach (var form in modlist.FormsOf(type) ?? [])
            {
                if (modlist.Record(form, type) is { Name.Length: > 0 } record)
                {
                    foreach (var (index, key) in Keys(record).Index())
                    {
                        counts[(form.ModKey, index, key)] = counts.GetValueOrDefault((form.ModKey, index, key)) + 1;
                    }
                }
            }
        }
        return counts;
    });

    /// <summary>The counts for a named item, in the order of its keys; nothing for an empty key.</summary>
    public IReadOnlyList<int> Of(IRecordContext item) =>
        [.. Keys(item).Index().Select(k => k.Item.Length == 0 ? 0 : Math.Max(_counts.Value.GetValueOrDefault((item.FormKey.ModKey, k.Index, k.Item)) - 1, 0))];

    private static IReadOnlyList<string> Keys(IRecordContext record) =>
        ItemWords.SeriesKeys(record.Name, record.Trait(RecordTrait.Model), record.EditorId);
}
