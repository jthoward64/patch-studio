// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An armor, weapon or leveled list as Complex Sorter's rules read it.</summary>
internal static class CsItems
{
    private const int ArmorResistance = 2;

    /// <returns>Null for anything but armor, weapons and leveled lists.</returns>
    public static CsItem? For(IRecordContext record, IModlistContext modlist)
    {
        var (type, nonPlayable, animation) = record.Record switch
        {
            IArmorGetter armor => ("ARMO", armor.MajorFlags.HasFlag(Armor.MajorFlag.NonPlayable), ""),
            IWeaponGetter weapon => ("WEAP", weapon.MajorFlags.HasFlag(Weapon.MajorFlag.NonPlayable), weapon.AnimationType.ToString()),
            ILeveledItemGetter => ("LVLI", false, ""),
            _ => (null, false, ""),
        };
        if (type is null)
        {
            return null;
        }
        var keywords = record.Keywords.Select(modlist.KeywordEditorId).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var namingRule = record.Link(RecordLink.InstanceNamingRule) is { } innr ? modlist.Record(innr, "InstanceNamingRules")?.EditorId ?? "" : null;
        return new CsItem(
            type,
            record.EditorId ?? "",
            record.Name ?? "",
            keywords,
            record.BipedSlots ?? new HashSet<int>(),
            IsArmor(record, keywords),
            animation,
            namingRule,
            nonPlayable,
            record.FormKey.ModKey.Name,
            record.Plugin.Name);
    }

    // recordIsArmor: a rating with an armor or hat keyword, or resistances summing above 2
    private static bool IsArmor(IRecordContext record, HashSet<string> keywords) =>
        (record.Field(RecordField.ArmorRating) > 0 && (keywords.Contains("ObjectTypeArmor") || keywords.Contains("ArmorTypeHat")))
        || (record.Record is IArmorGetter armor && armor.Resistances?.Sum(r => r.Value) > ArmorResistance);
}
