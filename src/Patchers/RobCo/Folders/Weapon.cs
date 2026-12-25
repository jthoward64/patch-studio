// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_weapons.cpp: named weapons are patched outright, then the rest scanned unless only names are given.</summary>
internal sealed class Weapon : RobCoFolder
{
    public override string Name => "weapon";

    public override string Switch => "iEnableWeaponPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Weapon"];

    public override string Filter => "filterByWeapons";

    public override bool AbortsReading(RobCoText text) => BadNumbers(text, "changeDamageTypes", FormNumbers) || BadNumbers(text, "damageTypesToChange", FormNumbers);

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var text = line.Text;
        var weaponList = text.Value("filterByHasAmmoFromWeaponList") is not null;
        var others = line.Listed("filterByAmmos") || line.Listed("filterByKeywords") || line.Listed("filterByKeywordsOr") || weaponList;
        var scan = line.Listed(Filter) && !others
            ? null
            : line.Scan(
                RecordTypes,
                [
                    line.Listed("filterByAmmos") ? line.LinksTo("filterByAmmos", RecordLink.Ammo) : null,
                    line.KeywordGroup("filterByKeywords", "filterByKeywordsOr"),
                    line.UnmodelledFilter("filterByHasAmmoFromWeaponList"),
                ],
                !line.Listed(Filter) && !others,
                [line.AnyKeyword("filterByKeywordsExcluded"), line.Named("filterByWeaponsExcluded"), line.UnmodelledFilter("filterByFlagsExcluded")]);
        return One(line.NamedOrScan(RecordTypes, Filter, scan),
        [
            .. line.Set("minRange", RecordField.RangeMin, CNumbers.Stof),
            .. line.Set("maxRange", RecordField.RangeMax, CNumbers.Stof),
            .. line.Set("attackDamage", RecordField.Damage, CNumbers.Stod, (0, ushort.MaxValue)),
            .. line.Add("attackDamageToAdd", RecordField.Damage, CNumbers.Stod, (0, ushort.MaxValue)),
            .. line.Multiply("attackDamageMult", RecordField.Damage, CNumbers.Stod, (0, ushort.MaxValue)),
            .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
            .. line.Set("value", RecordField.Value, CNumbers.Stod, (0, uint.MaxValue)),
            .. line.Set("attackActionPointCost", RecordField.ActionPointCost, CNumbers.Stof),
            .. line.UnmodelledActions("weaponHitType", "soundLevel"),
            .. line.Set("bashDamage", RecordField.BashDamage, CNumbers.Stof),
            .. line.UnmodelledActions("coneIronSightsMultiplier", "recoilDiminishSpringForce", "recoilPerShotMin", "recoilPerShotMax", "outOfRangeDamageMult"),
            .. line.AttachParentSlots(),
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
            .. Ammo(line),
            .. line.UnmodelledActions("setNewAmmoList", "aimModel", "changeDamageTypes", "damageTypesToChange", "damageTypesToRemove"),
            .. line.Name(caseSensitive: true),
            .. line.UnmodelledActions("overrideProjectile"),
            .. RobCoLinks.Read(line, "instanceNamingRule", RecordLink.InstanceNamingRule, nullIgnoresCase: true),
        ]);
    }

    // object_weapons.cpp:1121-1133: each entry that is ammunition is assigned in turn, so the last one wins
    private static IEnumerable<Change> Ammo(RobCoLineReader line)
    {
        var entries = line.Forms("setNewAmmo").Select(f => (Form: f, IsAmmo: line.Modlist.IsRecordType(f, RecordLinks.Takes(RecordLink.Ammo)!))).ToList();
        if (entries.Any(e => e.IsAmmo is null))
        {
            return line.UnmodelledActions("setNewAmmo");
        }
        return entries.LastOrDefault(e => e.IsAmmo == true) is { IsAmmo: true } last ? [new SetLink(RecordLink.Ammo, last.Form)] : [];
    }
}
