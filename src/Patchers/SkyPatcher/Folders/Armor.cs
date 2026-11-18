// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>armor.cpp: the MatchProgram filters with types, slots and addons, then <c>restrictTo*</c>.</summary>
internal sealed class Armor : ScanFolder
{
    public override string Name => "armor";

    public override string Switch => "iEnableArmorPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Armor"];

    protected override string NamedKey => "filterByArmors";

    protected override bool Names => true;

    protected override bool HasPlugins => true;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Given(line.ListFilter("filterByArmorTypes")),
        Given(SlotGroup(line)),
        Given(line.Listed("filterByArmorAddons") || line.Listed("filterByArmorAddonsOr")
            ? SkyPatcherLineReader.All(line.ListFilter("filterByArmorAddons"), line.ListFilter("filterByArmorAddonsOr"))
            : null),
    ];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) =>
    [
        line.ListFilter("filterByArmorTypesExcluded"),
        new AnyOf([.. line.Slots("filterByBipedSlotsExcluded").Select(s => new HasBipedSlot(s))]),
        line.ListFilter("filterByArmorAddonsExcluded"),
    ];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) =>
    [
        line.Listed("restrictToKeywords") ? line.AnyOf("restrictToKeywords", line.HasKeyword) : null,
        line.Listed("restrictToBipedSlots") ? new AnyOf([.. line.Slots("restrictToBipedSlots").Select(s => new HasBipedSlot(s))]) : null,
    ];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("mirrorArmor"),
        .. line.ListActions("reCalcArmorRating", "reCalcArmorRatingv2"),
        .. line.Set("damageResist", RecordField.ArmorRating, CNumbers.Stoi, v => Math.Max(v, 0)),
        .. line.Multiply("damageResistMultiply", RecordField.ArmorRating, CNumbers.Stof),
        .. line.ValueActions("damageResistMatch", "objectEffect"),
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.Slots("bipedSlotsToAdd").Select(s => (Change)new AddBipedSlot(s)),
        .. line.Slots("bipedSlotsToRemove").Select(s => (Change)new RemoveBipedSlot(s)),
        .. line.Name(),
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("valueMult", RecordField.Value, CNumbers.Stof),
        .. line.ValueActions(
            "armorType", "pickUpSound", "putDownSound", "modelFemale", "modelMale", "altBlockMaterialType", "blockBashImpactDataSet", "equipSlot",
            "enchantAmount", "clearArmorAddons"),
        .. line.ListActions("armorAddonsToRemove", "armorAddonsToAdd"),
        .. line.ValueActions(["templateArmor", "dwMatch", "valueMatch", "modelMatch", .. Bounds.Keys]),
        .. line.ListActions("armaRaceToAdd", "setFlags", "removeFlags"),
    ];

    // an entry naming no slot never matches, so it fails the AND list
    private static AllOf? SlotGroup(SkyPatcherLineReader line)
    {
        var all = line.Text.List("filterByBipedSlots");
        var any = line.Text.List("filterByBipedSlotsOr");
        if (all.Count == 0 && any.Count == 0)
        {
            return null;
        }
        List<RuleFilter> parts = [];
        if (all.Count > 0)
        {
            var slots = all.Select(RuleSlots.Read).ToList();
            parts.Add(slots.Any(s => s is null) ? SkyPatcherLineReader.Nothing : new AllOf([.. slots.Select(s => new HasBipedSlot(s!.Value))]));
        }
        if (any.Count > 0)
        {
            parts.Add(new AnyOf([.. line.Slots("filterByBipedSlotsOr").Select(s => new HasBipedSlot(s))]));
        }
        return new AllOf(parts);
    }
}
