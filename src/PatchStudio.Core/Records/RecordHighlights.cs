// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records;

/// <summary>The few things about each type of record that matter when patching it.</summary>
public static class RecordHighlights
{
    private static readonly RecordHighlight[] Carried = [new FieldHighlight(RecordField.Weight), new FieldHighlight(RecordField.Value)];

    private static readonly Dictionary<string, RecordHighlight[]> ByType = new(StringComparer.Ordinal)
    {
        ["Armor"] = [new SlotsHighlight(), new TraitHighlight(RecordTrait.ArmorType), new FieldHighlight(RecordField.ArmorRating), .. Carried],
        ["Weapon"] = [new TraitHighlight(RecordTrait.WeaponAnimation), new FieldHighlight(RecordField.Damage), new FieldHighlight(RecordField.Speed), new LinkHighlight(RecordLink.Ammo), .. Carried],
        ["Ammunition"] = [new FieldHighlight(RecordField.Damage), new FieldHighlight(RecordField.Value)],
        ["Npc"] = [new LinkHighlight(RecordLink.Race), new LinkHighlight(RecordLink.Class), new LinkHighlight(RecordLink.DefaultOutfit), new FieldHighlight(RecordField.Level)],
        ["Race"] = [new LinkHighlight(RecordLink.Skin)],
        ["Cell"] = [new LinkHighlight(RecordLink.Location)],
        ["Worldspace"] = [new LinkHighlight(RecordLink.Location), new LinkHighlight(RecordLink.ParentWorldspace)],
        ["Location"] = [new LinkHighlight(RecordLink.ParentLocation)],
        ["Book"] = Carried,
        ["Ingestible"] = Carried,
        ["Ingredient"] = Carried,
        ["MiscItem"] = Carried,
        ["Key"] = Carried,
        ["SoulGem"] = Carried,
        ["Scroll"] = Carried,
        ["LeveledItem"] = [new FieldHighlight(RecordField.ChanceNone)],
        ["LeveledNpc"] = [new FieldHighlight(RecordField.ChanceNone)],
        ["Spell"] = [new FieldHighlight(RecordField.BaseCost)],
    };

    /// <param name="recordType">The record type's name, such as <c>Armor</c>.</param>
    /// <returns>Nothing for a type without any.</returns>
    public static IReadOnlyList<RecordHighlight> For(string recordType) => ByType.GetValueOrDefault(recordType) ?? [];
}
