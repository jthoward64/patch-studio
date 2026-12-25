// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>weapon.cpp: the MatchProgram filters with animation, first-person model and skill, then <c>restrictTo*</c>.</summary>
internal sealed class Weapon : ScanFolder
{
    public override string Name => "weapon";

    public override string Switch => "iEnableWeaponPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Weapon"];

    public override string Filter => "filterByWeapons";

    protected override bool Names => true;

    protected override bool HasPlugins => true;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Given(line.ListFilter("filterByAnimationTypeOr")),
        Given(line.ListFilter("filterByFirstPersonModelOr")),
        Given(line.ListFilter("filterBySkills")),
    ];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) => [line.ListFilter("restrictToFlags"), line.ListFilter("restrictToSkills")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("mirrorWeapon"),
        .. line.Set("attackDamage", RecordField.Damage, CNumbers.Stod, Damage),
        .. line.Add("attackDamageToAdd", RecordField.Damage, CNumbers.Stod, SkyPatcherValues.DamageSum),
        .. line.ValueActions("critDamageSetToBase"),
        .. line.Set("critDamage", RecordField.CritDamage, CNumbers.Stod, Damage),
        .. line.Add("critDamageToAdd", RecordField.CritDamage, CNumbers.Stod, SkyPatcherValues.DamageSum),
        .. line.Multiply("critDamageMult", RecordField.CritDamage, CNumbers.Stod, SkyPatcherValues.DamageProduct),
        .. line.Set("critPercentMult", RecordField.CritChanceMult, CNumbers.Stof),
        .. line.Set("speed", RecordField.Speed, CNumbers.Stof),
        .. line.Multiply("speedMult", RecordField.Speed, CNumbers.Stof),
        .. line.Set("reach", RecordField.Reach, CNumbers.Stof),
        .. line.Set("rangeMin", RecordField.RangeMin, CNumbers.Stof),
        .. line.Set("rangeMax", RecordField.RangeMax, CNumbers.Stof),
        .. line.Set("stagger", RecordField.Stagger, CNumbers.Stof),
        .. line.Multiply("attackDamageMult", RecordField.Damage, CNumbers.Stod, SkyPatcherValues.DamageProduct),
        .. line.ValueActions("impactDataSet"),
        .. line.Text.Value("equipSound", notAfter: "un") is { } sound ? [new FrameworkAction(SkyPatcherFramework.Id, "equipSound", sound)] : Array.Empty<Change>(),
        .. line.ValueActions("unequipSound", "attackFailSound", "weaponHitType", "soundLevel"),
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("valueMult", RecordField.Value, CNumbers.Stod, SkyPatcherValues.Value),
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.ValueActions("objectEffect", "model", "modelFirstPerson"),
        .. line.Name(),
        .. line.ValueActions("valueMatch", "templateWeapon", "altBlockMaterialType", "blockBashImpactDataSet", "equipSlot", "enchantAmount", "attackDamageMatch"),
        .. line.ListActions("animationType", "skillType", "setFlags", "removeFlags"),
        .. line.ValueActions([.. Bounds.Keys, "acswMatch", "dwMatch"]),
    ];

    // attack and critical damage: floored, clamped to 0-65535 (weapon.cpp:336-346)
    private static double Damage(double value) => Math.Clamp(Math.Floor(value), 0, ushort.MaxValue);
}
