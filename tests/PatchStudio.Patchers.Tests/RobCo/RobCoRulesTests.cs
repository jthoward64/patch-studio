// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Patchers.Tests.RobCo;

/// <summary>RobCo Patcher's reading and matching as docs/rule-syntax/robco.md maps them from its source.</summary>
public sealed class RobCoRulesTests
{
    private const string Root = "F4SE/Plugins/RobCo_Patcher";

    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly Keyword _a;
    private readonly Keyword _b;
    private readonly TestModlist _modlist;

    public RobCoRulesTests()
    {
        _a = _master.Keywords.AddNew("A");
        _b = _master.Keywords.AddNew("B");
        _modlist = new TestModlist(GameRelease.Fallout4, _master);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = """
            [Patcher]
            iEnableArmorPatching=1
            iEnableWeaponPatching=1
            iEnableAmmoPatching=1
            iEnableMiscPatching=1
            iEnableRacePatching=1
            iEnableNPCPatching=1
            iEnableFormlistPatching=1
            iEnableLeveledListPatching=1
            """;
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private IRuntimeLayer Layer() => BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem();

    private IReadOnlyList<Change> Changes(IMajorRecordGetter record) => [.. Layer().ExpandDeclared(_modlist.Context(record)).Select(e => e.Change)];

    private static AddKeyword Adds(Keyword keyword) => new(new KeywordForm(keyword.FormKey));

    [Fact]
    public void ASwitchIsReadByItsLeadingIntegerAsGetPrivateProfileIntReadsIt()
    {
        var vest = _master.Armors.AddNew("Vest");
        var gun = _master.Weapons.AddNew("Gun");
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1 ; on\niEnableWeaponPatching=0x0\n";
        _modlist.Files[$"{Root}/armor/a.ini"] = $"filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"filterByWeapons={Pipe(gun)}:keywordsToAdd={Pipe(_a)}";

        Changes(vest).ShouldBe([Adds(_a)]);
        Changes(gun).ShouldBeEmpty();
    }

    [Fact]
    public void FilesMustEndInIniAndAPluginNamedFileNeedsThatWholeName()
    {
        var vest = _master.Armors.AddNew("Vest");
        _modlist.Files[$"{Root}/armor/a.ini.bak"] = $"filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/armor/Fallout4.esm_extra.ini"] = $"filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/armor/Missing.ESP.ini"] = $"filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_b)}";

        Changes(vest).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void FilesApplyBreadthFirstInWineOrder()
    {
        var vest = _master.Armors.AddNew("Vest");
        _modlist.Files[$"{Root}/armor/b.ini"] = $"filterByArmors={Pipe(vest)}:weight=2";
        _modlist.Files[$"{Root}/armor/A.ini"] = $"filterByArmors={Pipe(vest)}:weight=1";
        _modlist.Files[$"{Root}/armor/a/z.ini"] = $"filterByArmors={Pipe(vest)}:weight=3";
        _modlist.Files[$"{Root}/armor/c.ini"] = $"filterByArmors={Pipe(vest)}:weightMult=10";

        Changes(vest).ShouldBe([new SetField(RecordField.Weight, 3)]);
    }

    [Fact]
    public void OnlyASlashStartsAComment()
    {
        var vest = _master.Armors.AddNew("Vest");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            ;filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_a)}
             //filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_b)}
            //filterByArmors={Pipe(vest)}:weight=1
            """;

        // the leading ';' and the leading space hide the first key, so neither line names the vest: both match every armor
        Changes(vest).ShouldBe([Adds(_a), Adds(_b)], ignoreOrder: true);
    }

    [Fact]
    public void AByteOrderMarkHidesTheFirstKeyOfTheFile()
    {
        var vest = _master.Armors.AddNew("Vest");
        var coat = _master.Armors.AddNew("Coat");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"﻿filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_a)}";

        Changes(coat).ShouldBe([Adds(_a)]);
    }

    [Fact]
    public void ABlankListEntryCountsSoTheLineMatchesNothing()
    {
        var vest = _master.Armors.AddNew("Vest");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"filterByKeywords= :keywordsToAdd={Pipe(_a)}";

        Changes(vest).ShouldBeEmpty();
    }

    [Fact]
    public void AnAndListHoldsThroughTheKeywordsThatResolve()
    {
        var vest = _master.Armors.AddNew("Vest");
        vest.Keywords = [_a.ToLink()];
        _modlist.Files[$"{Root}/armor/a.ini"] = $"filterByKeywords={Pipe(_a)},Missing.esp|800,Fallout4.esm|FFFFF:keywordsToAdd={Pipe(_b)}";

        Changes(vest).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void NumbersReadAsTheStandardLibraryReadsThemInTheFolderOrderOfActions()
    {
        var vest = _master.Armors.AddNew("Vest");
        var coat = _master.Armors.AddNew("Coat");
        var cape = _master.Armors.AddNew("Cape");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByArmors={Pipe(vest)}:damageResistMult=2:damageResist=10abc
            filterByArmors={Pipe(coat)}:damageResist=70000:weight=-1.5e1
            filterByArmors={Pipe(cape)}:damageResist=-5:damageResistToAdd=3
            """;

        Changes(vest).ShouldBe([new SetField(RecordField.ArmorRating, 20)]);
        Changes(coat).ShouldBe([new SetField(RecordField.Weight, -15)]);
        Changes(cape).ShouldBe([new SetField(RecordField.ArmorRating, 3)]);
    }

    [Fact]
    public void WhatALineComputesForAWholeNumberIsCutShortAndChangesNothingOutOfRange()
    {
        var vest = _master.Armors.AddNew("Vest");
        vest.ArmorRating = 10;
        var coat = _master.Armors.AddNew("Coat");
        coat.ArmorRating = 10;
        var gun = _master.Weapons.AddNew("Gun");
        gun.BaseDamage = 7;
        var round = _master.Ammunitions.AddNew("Round");
        round.Value = 5;
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByArmors={Pipe(vest)}:damageResistMult=1.29
            filterByArmors={Pipe(coat)}:damageResist=-0.5:damageResistToAdd=-20:damageResistMult=7000
            """;
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"filterByWeapons={Pipe(gun)}:attackDamageToAdd=1.9:attackDamageMult=1.1";
        _modlist.Files[$"{Root}/ammo/a.ini"] = $"filterByAmmos={Pipe(round)}:valueMult=1.5";

        Changes(vest).ShouldBe([new SetField(RecordField.ArmorRating, 12)]);
        Changes(coat).ShouldBeEmpty();
        Changes(gun).ShouldBe([new SetField(RecordField.Damage, 8)]);
        Changes(round).ShouldBe([new SetField(RecordField.Value, 7)]);
    }

    [Fact]
    public void AmmoIsLighterThanItsLimitAsFloatsCompare()
    {
        var round = _master.Ammunitions.AddNew("Round");
        round.Weight = 0.7f;
        _modlist.Files[$"{Root}/ammo/a.ini"] = $"""
            filterByWeightLessThan=0.7:keywordsToAdd={Pipe(_a)}
            filterByWeightLessThan=0.71:keywordsToAdd={Pipe(_b)}
            """;

        Changes(round).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void WeaponRangesActionPointCostAndTheLastAmmunitionOfSetNewAmmoAreRead()
    {
        var shells = _master.Ammunitions.AddNew("Shells");
        var cells = _master.Ammunitions.AddNew("Cells");
        var shotgun = _master.Weapons.AddNew("Shotgun");
        var rifle = _master.Weapons.AddNew("Rifle");
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"""
            filterByWeapons={Pipe(shotgun)}:minRange=64:maxRange=512:attackActionPointCost=25.5:setNewAmmo={Pipe(shells)},{Pipe(cells)},{Pipe(_a)}
            filterByWeapons={Pipe(rifle)}:setNewAmmo={Pipe(_a)},Missing.esp|800
            """;

        Changes(shotgun).ShouldBe(
        [
            new SetField(RecordField.RangeMin, 64),
            new SetField(RecordField.RangeMax, 512),
            new SetField(RecordField.ActionPointCost, 25.5),
            new SetLink(RecordLink.Ammo, cells.FormKey),
        ], ignoreOrder: true);
        Changes(rifle).ShouldBeEmpty();
    }

    [Fact]
    public void WeaponsAreFoundByTheirAmmunitionAsEarlierLinesLeaveItAndAnAmmoListResolvingNothingFindsNone()
    {
        var shells = _master.Ammunitions.AddNew("Shells");
        var cells = _master.Ammunitions.AddNew("Cells");
        var shotgun = _master.Weapons.AddNew("Shotgun");
        shotgun.Ammo.SetTo(shells);
        var laser = _master.Weapons.AddNew("Laser");
        laser.Ammo.SetTo(cells);
        var pipe = _master.Weapons.AddNew("Pipe");
        pipe.Ammo.SetTo(shells);
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"""
            filterByWeapons={Pipe(pipe)}:setNewAmmo={Pipe(cells)}
            filterByAmmos={Pipe(cells)},{Pipe(_a)}:keywordsToAdd={Pipe(_a)}
            filterByAmmos=Missing.esp|800:keywordsToAdd={Pipe(_b)}
            """;

        Changes(shotgun).ShouldBeEmpty();
        Changes(laser).ShouldBe([Adds(_a)]);
        Changes(pipe).ShouldBe([new SetLink(RecordLink.Ammo, cells.FormKey), Adds(_a)], ignoreOrder: true);
    }

    [Fact]
    public void ObjectModsAreFoundByTheirAttachPointAsEarlierLinesLeaveIt()
    {
        var muzzle = _master.Keywords.AddNew("ap_gun_Muzzle");
        muzzle.Type = Keyword.TypeEnum.AttachPoint;
        var scope = _master.Keywords.AddNew("ap_gun_Scope");
        scope.Type = Keyword.TypeEnum.AttachPoint;
        var suppressor = new WeaponModification(_master) { EditorID = "Suppressor" };
        suppressor.AttachPoint.SetTo(scope);
        var sight = new WeaponModification(_master) { EditorID = "Sight" };
        sight.AttachPoint.SetTo(scope);
        _master.ObjectModifications.Add(suppressor);
        _master.ObjectModifications.Add(sight);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableObjectModificationPatching=1\n";
        _modlist.Files[$"{Root}/objectModification/a.ini"] = $"""
            filterByOMod={Pipe(suppressor)}:setAttachPoint={Pipe(muzzle)}
            filterByAttachPoint={Pipe(muzzle)}:attachParentSlotKeywordsToAdd={Pipe(_a)}
            """;

        Changes(suppressor).ShouldBe([new SetLink(RecordLink.AttachPoint, muzzle.FormKey), new AddAttachParentSlot(_a.FormKey)], ignoreOrder: true);
        Changes(sight).ShouldBeEmpty();
    }

    [Fact]
    public void NamingRulesWorkbenchesAndAttachPointsAreReadWithEachFoldersNullAndAnAttachPointNeedsAnAttachPointKeyword()
    {
        var naming = _master.InstanceNamingRules.AddNew("dn_Gun");
        var bench = _master.Keywords.AddNew("WorkbenchWeapon");
        var muzzle = _master.Keywords.AddNew("ap_gun_Muzzle");
        muzzle.Type = Keyword.TypeEnum.AttachPoint;
        var vest = _master.Armors.AddNew("Vest");
        vest.InstanceNaming.SetTo(naming);
        var pistol = _master.Weapons.AddNew("Pistol");
        var recipe = _master.ConstructibleObjects.AddNew("Recipe");
        recipe.WorkbenchKeyword.SetTo(bench);
        var other = _master.ConstructibleObjects.AddNew("Other");
        other.WorkbenchKeyword.SetTo(bench);
        var suppressor = new WeaponModification(_master) { EditorID = "Suppressor" };
        var scope = new WeaponModification(_master) { EditorID = "Scope" };
        _master.ObjectModifications.Add(suppressor);
        _master.ObjectModifications.Add(scope);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableConstructibleObjectPatching=1\niEnableObjectModificationPatching=1\n";
        _modlist.Files[$"{Root}/armor/a.ini"] = $"filterByArmors={Pipe(vest)}:instanceNamingRule=NULL";
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"filterByWeapons={Pipe(pistol)}:instanceNamingRule={Pipe(naming)}";
        _modlist.Files[$"{Root}/constructibleObject/a.ini"] = $"""
            filterByCobjs={Pipe(recipe)}:workbenchKeyword=null
            filterByCobjs={Pipe(other)}:workbenchKeyword=NULL
            """;
        _modlist.Files[$"{Root}/objectModification/a.ini"] = $"""
            filterByOMod={Pipe(suppressor)}:setAttachPoint={Pipe(muzzle)}
            filterByOMod={Pipe(scope)}:setAttachPoint={Pipe(bench)}
            """;

        Changes(vest).ShouldBe([new SetLink(RecordLink.InstanceNamingRule, null)]);
        Changes(pistol).ShouldBe([new SetLink(RecordLink.InstanceNamingRule, naming.FormKey)]);
        Changes(recipe).ShouldBe([new SetLink(RecordLink.WorkbenchKeyword, null)]);
        Changes(other).ShouldBeEmpty();
        Changes(suppressor).ShouldBe([new SetLink(RecordLink.AttachPoint, muzzle.FormKey)]);
        Changes(scope).ShouldBeEmpty();
        Layer().Problems.Select(p => p.Text).ShouldContain(p => p.Contains("setAttachPoint", StringComparison.Ordinal));
    }

    [Fact]
    public void ObjectModKeywordPropertiesAreReadAsKeywordsOnWeaponAndArmorModsOnly()
    {
        var weaponMod = new WeaponModification(_master) { EditorID = "WeaponMod" };
        weaponMod.Properties.Add(new ObjectModFormLinkIntProperty<Weapon.Property>
        {
            Property = Weapon.Property.Keywords,
            Record = new Mutagen.Bethesda.Plugins.FormLink<IFallout4MajorRecordGetter>(_b.FormKey),
            FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Add,
        });
        var npcMod = new NpcModification(_master) { EditorID = "NpcMod" };
        var rock = _master.Statics.AddNew("Rock");
        _master.ObjectModifications.Add(weaponMod);
        _master.ObjectModifications.Add(npcMod);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableObjectModificationPatching=1\n";
        _modlist.Files[$"{Root}/objectModification/a.ini"] =
            $"filterByOMod={Pipe(weaponMod)},{Pipe(npcMod)}:oModPropertiesToAdd=Keywords ~ FORM ~ Add ~ {Pipe(_a)}, keywords~form,int~add~{Pipe(rock)}~0, keywords~formint~add~{Pipe(_b)}:removeOModPropertiesForm={Pipe(_b)},{Pipe(rock)}";

        // b goes, and formint without its fifth part does not add it back
        Changes(weaponMod).ShouldBe([Adds(_a), new RemoveKeyword(new KeywordForm(_b.FormKey))], ignoreOrder: true);
        Changes(npcMod).ShouldBeEmpty();
        var problems = Layer().Problems.Select(p => p.Text).ToList();
        problems.ShouldContain(p => p.Contains("oModPropertiesToAdd", StringComparison.Ordinal));
        problems.ShouldNotContain(p => p.Contains("removeOModPropertiesForm", StringComparison.Ordinal));
    }

    [Fact]
    public void ObjectModFormPropertiesNamingAFormAreSwappedForAnotherButFormAndFloatPairsAreNot()
    {
        var old = _master.Ammunitions.AddNew("OldAmmo");
        var replacement = _master.Ammunitions.AddNew("NewAmmo");
        var mod = new WeaponModification(_master) { EditorID = "Receiver" };
        mod.Properties.Add(new ObjectModFormLinkIntProperty<Weapon.Property>
        {
            Property = Weapon.Property.Ammo,
            Record = new Mutagen.Bethesda.Plugins.FormLink<IFallout4MajorRecordGetter>(old.FormKey),
            FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Set,
        });
        mod.Properties.Add(new ObjectModFormLinkFloatProperty<Weapon.Property>
        {
            Property = Weapon.Property.DamageTypeValues,
            Record = new Mutagen.Bethesda.Plugins.FormLink<IFallout4MajorRecordGetter>(old.FormKey),
            Value = 5,
            FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FloatFunctionType.Add,
        });
        _master.ObjectModifications.Add(mod);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableObjectModificationPatching=1\n";
        _modlist.Files[$"{Root}/objectModification/a.ini"] =
            $"filterByOMod={Pipe(mod)}:changeOModPropertiesForm={Pipe(old)}={Pipe(replacement)}, Missing.esp|800={Pipe(old)}";
        var ammo = _modlist.Context(mod).ObjectModProperties!.Single(p => p.Type == ObjectModValueType.FormInt);

        Changes(mod).ShouldBe([new RemoveObjectModProperty(ammo), new AddObjectModProperty(ammo with { Form = replacement.FormKey })], ignoreOrder: true);
        Layer().Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ObjectModPropertiesAreTakenOffByFormByPairAndByTheNameEachModsTargetGivesBeforeAnyAreAdded()
    {
        var fire = _master.Keywords.AddNew("Fire");
        var shells = _master.Ammunitions.AddNew("Shells");
        var mod = new WeaponModification(_master) { EditorID = "Receiver" };
        mod.Properties.AddRange(
        [
            new ObjectModFormLinkIntProperty<Weapon.Property>
            {
                Property = Weapon.Property.Keywords,
                Record = Link(_a),
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Remove,
            },
            new ObjectModFormLinkIntProperty<Weapon.Property>
            {
                Property = Weapon.Property.Keywords,
                Record = Link(_b),
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Add,
            },
            new ObjectModFormLinkFloatProperty<Weapon.Property>
            {
                Property = Weapon.Property.DamageTypeValues,
                Record = Link(fire),
                Value = 5,
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FloatFunctionType.Add,
            },
            new ObjectModFormLinkIntProperty<Weapon.Property>
            {
                Property = Weapon.Property.Ammo,
                Record = Link(fire),
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Set,
            },
            new ObjectModFloatProperty<Weapon.Property>
            {
                Property = Weapon.Property.Weight,
                Value = 2,
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FloatFunctionType.Set,
            },
        ]);
        var lining = new ArmorModification(_master) { EditorID = "Lining" };
        lining.Properties.Add(new ObjectModFloatProperty<Armor.Property>
        {
            Property = Armor.Property.Weight,
            Value = 3,
            FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FloatFunctionType.Set,
        });
        _master.ObjectModifications.Add(mod);
        _master.ObjectModifications.Add(lining);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableObjectModificationPatching=1\n";
        // fire is held as a pair and, by the ammo property, as a form: only the pair goes
        _modlist.Files[$"{Root}/objectModification/a.ini"] =
            $"filterByOMod={Pipe(mod)},{Pipe(lining)}:removeOModPropertiesForm={Pipe(_a)},{Pipe(_b)},Missing.esp|800:removeOModPropertiesVP={Pipe(fire)}:removeOModProperties=weight"
            + $":oModPropertiesToAdd=ammo~form~set~{Pipe(shells)}";
        var held = _modlist.Context(mod).ObjectModProperties!;
        var ammo = held.Single(p => p.Name == "Ammo");

        Changes(mod).ShouldBe(
        [
            new RemoveKeyword(new KeywordForm(_b.FormKey)),
            .. held.Where(p => p != ammo).Select(p => (Change)new RemoveObjectModProperty(p)),
            new AddObjectModProperty(ammo with { Form = shells.FormKey }),
        ], ignoreOrder: true);
        Changes(lining).ShouldBe([new RemoveObjectModProperty(_modlist.Context(lining).ObjectModProperties!.ShouldHaveSingleItem())]);
        Layer().Problems.ShouldBeEmpty();
    }

    private static Mutagen.Bethesda.Plugins.FormLink<IFallout4MajorRecordGetter> Link(Keyword keyword) => new(keyword.FormKey);

    [Fact]
    public void AttachParentSlotsAreAddedThenRemovedOnWeaponsArmorAndObjectMods()
    {
        var rock = _master.Statics.AddNew("Rock");
        var gun = _master.Weapons.AddNew("Gun");
        gun.AttachParentSlots = [_a.ToLink()];
        var vest = _master.Armors.AddNew("SlotVest");
        var mod = new WeaponModification(_master) { EditorID = "SlotMod" };
        _master.ObjectModifications.Add(mod);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableObjectModificationPatching=1\n";
        _modlist.Files[$"{Root}/weapon/slots.ini"] = $"filterByWeapons={Pipe(gun)}:attachParentSlotKeywordsToRemove={Pipe(_a)},{Pipe(_b)}:attachParentSlotKeywordsToAdd={Pipe(_b)},{Pipe(rock)}";
        _modlist.Files[$"{Root}/armor/slots.ini"] = $"filterByArmors={Pipe(vest)}:keywordsToAdd={Pipe(_a)}:attachParentSlotKeywordsToAdd={Pipe(_b)}";
        _modlist.Files[$"{Root}/objectModification/slots.ini"] = $"filterByOMod={Pipe(mod)}:attachParentSlotKeywordsToAdd={Pipe(_a)}";

        Changes(gun).ShouldBe([new RemoveAttachParentSlot(_a.FormKey)]);
        Changes(vest).ShouldBe([Adds(_a), new AddAttachParentSlot(_b.FormKey)], ignoreOrder: true);
        Changes(mod).ShouldBe([new AddAttachParentSlot(_a.FormKey)]);
    }

    [Fact]
    public void ObjectModPropertiesToAddAreReadByTheNamesOfEachModsTarget()
    {
        var shells = _master.Ammunitions.AddNew("Shells");
        var shellList = _master.LeveledItems.AddNew("LL_Shells");
        var gunMod = new WeaponModification(_master) { EditorID = "GunMod" };
        var vestMod = new ArmorModification(_master) { EditorID = "VestMod" };
        var botMod = new NpcModification(_master) { EditorID = "BotMod" };
        _master.ObjectModifications.Add(gunMod);
        _master.ObjectModifications.Add(vestMod);
        _master.ObjectModifications.Add(botMod);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableObjectModificationPatching=1\n";
        _modlist.Files[$"{Root}/objectModification/a.ini"] = $"filterByOMod={Pipe(gunMod)},{Pipe(vestMod)},{Pipe(botMod)}"
            + $":oModPropertiesToAdd=Ammo~form~set~{Pipe(shells)}, attackdamage~float~mul~0.25, npcaddammolist ~ form,int ~ set ~ {Pipe(shellList)} ~ 3, rating~float~add~5, bogus~float~set~1";

        Changes(gunMod).ShouldBe(
        [
            new AddObjectModProperty(new ObjectModProperty("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set, Form: shells.FormKey)),
            new AddObjectModProperty(new ObjectModProperty("AttackDamage", ObjectModValueType.Number, ObjectModFunction.MultAndAdd, 0.25)),
            new AddObjectModProperty(new ObjectModProperty("NPCAmmoList", ObjectModValueType.FormInt, ObjectModFunction.Set, Form: shellList.FormKey)),
        ], ignoreOrder: true);
        Changes(vestMod).ShouldBe([new AddObjectModProperty(new ObjectModProperty("Rating", ObjectModValueType.Number, ObjectModFunction.Add, 5))]);
        Changes(botMod).ShouldBeEmpty();
        Layer().Problems.Select(p => p.Text).ShouldContain(p => p.Contains("oModPropertiesToAdd", StringComparison.Ordinal));
    }

    [Fact]
    public void ALightPluginsFormTakesTheLowTwelveBits()
    {
        var light = new Fallout4Mod(ModKey.FromFileName("Small.esl"), Fallout4Release.Fallout4);
        var vest = light.Armors.AddNew("Vest");
        var modlist = new TestModlist(GameRelease.Fallout4, _master, light);
        foreach (var file in _modlist.Files)
        {
            modlist.Files[file.Key] = file.Value;
        }
        modlist.Files[$"{Root}/armor/a.ini"] = $"filterByArmors=Small.esl|FE{vest.FormKey.ID:X6}:keywordsToAdd={Pipe(_a)}";

        BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(modlist.Context(vest)).Select(e => e.Change).ShouldBe([Adds(_a)]);
    }

    [Fact]
    public void AmmoNeverReadsKeywordFiltersAndALineWithoutFiltersMatchesNoAmmo()
    {
        var round = _master.Ammunitions.AddNew("Round");
        round.Keywords = [_a.ToLink()];
        _modlist.Files[$"{Root}/ammo/a.ini"] = $"""
            filterByKeywords={Pipe(_b)}:weight=1
            keywordsToAdd={Pipe(_b)}
            filterByWeightLessThan= :fullName=~Any~
            """;

        Changes(round).ShouldBe([new SetName("Any")]);
    }

    [Fact]
    public void NamedWeaponsAmmoAndMiscBypassExclusions()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var round = _master.Ammunitions.AddNew("Round");
        round.Name = "Round";
        var junk = _master.MiscItems.AddNew("Junk");
        gun.Keywords = [_a.ToLink()];
        junk.Keywords = [_a.ToLink()];
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"filterByWeapons={Pipe(gun)}:filterByKeywordsExcluded={Pipe(_a)}:keywordsToAdd={Pipe(_b)}";
        _modlist.Files[$"{Root}/ammo/a.ini"] = $"filterByAmmos={Pipe(round)}:filterByNameContainsExclude=round:keywordsToAdd={Pipe(_b)}";
        _modlist.Files[$"{Root}/misc/a.ini"] = $"filterByMiscs={Pipe(junk)}:filterByKeywordsExcluded={Pipe(_a)}:keywordsToAdd={Pipe(_b)}";

        Changes(gun).ShouldBe([Adds(_b)]);
        Changes(round).ShouldBe([Adds(_b)]);
        Changes(junk).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void MiscWithoutFiltersMatchesNothingAndNoneIsAbsent()
    {
        var junk = _master.MiscItems.AddNew("Junk");
        junk.Keywords = [_a.ToLink()];
        _modlist.Files[$"{Root}/misc/a.ini"] = $"""
            weight=4
            filterByHasComponent=none:filterByKeywords={Pipe(_a)}:keywordsToAdd={Pipe(_b)}
            """;

        Changes(junk).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void ScansSkipDeletedRecords()
    {
        var vest = _master.Armors.AddNew("Vest");
        vest.IsDeleted = true;
        _modlist.Files[$"{Root}/armor/a.ini"] = $"keywordsToAdd={Pipe(_a)}";

        Changes(vest).ShouldBeEmpty();
    }

    [Fact]
    public void ANumberRobCoCannotReadStopsItBeforeAnyLineOfItsFileAndEverythingAfter()
    {
        var vest = _master.Armors.AddNew("Vest");
        var gun = _master.Weapons.AddNew("Gun");
        _modlist.Files[$"{Root}/weapon/0.ini"] = $"filterByWeapons={Pipe(gun)}:weight=3";
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"""
            filterByWeapons={Pipe(gun)}:keywordsToAdd={Pipe(_a)}
            filterByWeapons={Pipe(gun)}:changeDamageTypes=Fallout4.esm|60A87=.
            filterByWeapons={Pipe(gun)}:keywordsToAdd={Pipe(_b)}
            """;
        _modlist.Files[$"{Root}/armor/a.ini"] = $"keywordsToAdd={Pipe(_a)}";

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(gun)).Select(e => e.Change).ShouldBe([new SetField(RecordField.Weight, 3)]);
        layer.ExpandDeclared(_modlist.Context(vest)).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("weapon/a.ini:2", StringComparison.Ordinal) && p.Contains("no line of its file", StringComparison.Ordinal));
    }

    [Fact]
    public void ANumberTooLargeToApplyStopsRobCoAfterTheLinesBeforeIt()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var raider = _master.Npcs.AddNew("Raider");
        _modlist.Files[$"{Root}/npc/a.ini"] = $"""
            filterByNpcs={Pipe(raider)}:keywordsToAdd={Pipe(_a)}
            filterByNpcs={Pipe(raider)}:level=1e99
            filterByNpcs={Pipe(raider)}:objectsToAdd={Pipe(gun)}=1
            """;

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(raider)).Select(e => e.Change).ShouldBe([Adds(_a)]);
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("npc/a.ini:2", StringComparison.Ordinal) && p.Contains("no later line or folder applies", StringComparison.Ordinal));
    }

    [Fact]
    public void ObjectModFiltersKeepBlankEntriesAndNoneSoABlankNameIsInEveryNameAndNoneIsAFormNoModHolds()
    {
        var mod = new WeaponModification(_master) { EditorID = "Receiver", Name = "Heavy Receiver" };
        _master.ObjectModifications.Add(mod);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] += "\niEnableObjectModificationPatching=1\n";

        IReadOnlyList<Change> With(string filters)
        {
            _modlist.Files[$"{Root}/objectModification/a.ini"] = $"{filters}:attachParentSlotKeywordsToAdd={Pipe(_a)}";
            return Changes(mod);
        }

        Change added = new AddAttachParentSlot(_a.FormKey);
        With("filterByForms=none").ShouldBeEmpty();
        With($"filterByForms={Pipe(_a)},none").ShouldBeEmpty();
        With("filterByPropertiesAnd=weight,none").ShouldBeEmpty();
        With("filterByPropertiesOr=none").ShouldBeEmpty();
        With("filterByForms=none:filterByNameContainsOr=heavy").ShouldBe([added]);
        With("filterByForms=none:filterByNameContainsOr=heavy:filterConnection=and,").ShouldBeEmpty();
        With("filterByNameContainsOr=barrel,,stock").ShouldBe([added]);
        With("filterByNameContainsOr=barrel,stock,").ShouldBeEmpty();
        With("filterByNameContainsExclude=barrel,,stock").ShouldBeEmpty();
    }

    [Fact]
    public void WeaponNamesNeedTheKeysExactCaseAndNamesAreTrimmed()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var vest = _master.Armors.AddNew("Vest");
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"filterByWeapons={Pipe(gun)}:FullName=~Rifle~";
        _modlist.Files[$"{Root}/armor/a.ini"] = $"filterByArmors={Pipe(vest)}:FullName=~  Jacket ~";

        Changes(gun).ShouldBeEmpty();
        Changes(vest).ShouldBe([new SetName("Jacket")]);
    }

    [Fact]
    public void RacesNpcsFormListsAndLeveledListsAreRead()
    {
        var human = _master.Races.AddNew("Human");
        var settler = _master.Npcs.AddNew("Settler");
        settler.Keywords = [_a.ToLink()];
        var list = _master.FormLists.AddNew("List");
        var loot = _master.LeveledItems.AddNew("Loot");
        var gun = _master.Weapons.AddNew("Gun");
        _modlist.Files[$"{Root}/race/a.ini"] = $"filterByRaces={Pipe(human)}:keywordsToAdd={Pipe(_b)}";
        _modlist.Files[$"{Root}/npc/a.ini"] = $"filterByKeywords={Pipe(_a)}:keywordsToAdd={Pipe(_b)}:objectsToAdd={Pipe(gun)}=2";
        _modlist.Files[$"{Root}/formList/a.ini"] = $"filterByFormLists={Pipe(list)}:formsToRemove={Pipe(loot)}:formsToAdd={Pipe(gun)}";
        _modlist.Files[$"{Root}/leveledList/a.ini"] = $"filterByLLs={Pipe(loot)}:addToLLs={Pipe(gun)}~5~1~0";

        Changes(human).ShouldBe([Adds(_b)]);
        Changes(settler).ShouldBe([Adds(_b), new DistributeItem(gun.FormKey, Count: 2)]);
        Changes(list).ShouldBe([new RemoveFromFormList(loot.FormKey), new AddToFormList(gun.FormKey)]);
        Changes(loot).ShouldBe([new DistributeItem(gun.FormKey, 5, 1)]);
    }

    [Fact]
    public void NpcsJoinAndLeaveFactionsTakePerksSpellsOutfitsASkinARaceAndAClassAsRobCoSetsThem()
    {
        var town = _master.Factions.AddNew("Town");
        var guild = _master.Factions.AddNew("Guild");
        var perk = _master.Perks.AddNew("Armsman");
        var spell = _master.Spells.AddNew("Regen");
        var outfit = _master.Outfits.AddNew("GuardOutfit");
        var skin = _master.Armors.AddNew("SkinGuard");
        var human = _master.Races.AddNew("Human");
        var ghoul = _master.Races.AddNew("Ghoul");
        var soldier = _master.Classes.AddNew("Soldier");
        var loot = _master.LeveledItems.AddNew("Loot");
        var guard = _master.Npcs.AddNew("Guard");
        guard.Race.SetTo(human);
        guard.Skin.SetTo(skin);
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        var hermit = _master.Npcs.AddNew("Hermit");
        _modlist.Files[$"{Root}/npc/a.ini"] = string.Join('\n',
            $"filterByNpcs={Pipe(guard)}:factionsToRemove={Pipe(town)}:factionsToAdd={Pipe(guild)}=2:perksToAdd={Pipe(perk)},{Pipe(spell)}:spellsToAdd={Pipe(spell)}:outfitDefault={Pipe(outfit)}:outfitSleep=null:skin=null:race={Pipe(ghoul)}:class={Pipe(soldier)}",
            $"filterByNpcs={Pipe(hermit)}:factionsToAdd={Pipe(guild)}=1~3:deathItem={Pipe(loot)}");

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(guard)).Select(e => e.Change).ShouldBe(
        [
            new RemoveEntry(RecordList.Factions, town.FormKey),
            new AddEntry(RecordList.Factions, guild.FormKey, 2),
            new AddEntry(RecordList.Perks, perk.FormKey, 1),
            new AddEntry(RecordList.Spells, spell.FormKey),
            new SetLink(RecordLink.DefaultOutfit, outfit.FormKey),
            new SetLink(RecordLink.Skin, null),
            new SetLink(RecordLink.Race, ghoul.FormKey),
            new SetLink(RecordLink.Class, soldier.FormKey),
        ], ignoreOrder: true);
        layer.ExpandDeclared(_modlist.Context(hermit)).Select(e => e.Change).ShouldBe([new SetLink(RecordLink.DeathItem, loot.FormKey)]);
        layer.Problems.Select(p => p.Text).ShouldBe([$"unsupported actions (factionsToAdd); not applied: 1 lines, such as {Root}/npc/a.ini:2"]);
    }

    [Fact]
    public void RacesTakeTheSpellsTheirLineNamesAndNotOtherForms()
    {
        var regen = _master.Spells.AddNew("Regen");
        var perk = _master.Perks.AddNew("Armsman");
        var human = _master.Races.AddNew("Human");
        _modlist.Files[$"{Root}/race/a.ini"] = $"filterByRaces={Pipe(human)}:spellsToAdd={Pipe(regen)},{Pipe(perk)}";

        Changes(human).ShouldBe([new AddEntry(RecordList.Spells, regen.FormKey)]);
        Layer().Problems.ShouldBeEmpty();
    }

    [Fact]
    public void NpcsAreFilteredByTheFactionsTheyAreInEveryOneAnyOrNone()
    {
        var town = _master.Factions.AddNew("Town");
        var guild = _master.Factions.AddNew("Guild");
        var gun = _master.Weapons.AddNew("Gun");
        var guard = _master.Npcs.AddNew("Guard");
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        guard.Factions.Add(new RankPlacement { Faction = guild.ToLink() });
        var hermit = _master.Npcs.AddNew("Hermit");
        hermit.Factions.Add(new RankPlacement { Faction = town.ToLink() });
        _modlist.Files[$"{Root}/npc/a.ini"] = string.Join('\n',
            $"filterByFactions={Pipe(town)},{Pipe(guild)},{Pipe(gun)}:keywordsToAdd={Pipe(_a)}",
            $"filterByFactionsOr={Pipe(guild)}:filterByFactionsExcluded={Pipe(town)}:keywordsToAdd={Pipe(_b)}",
            $"filterByFactions={Pipe(gun)}:objectsToAdd={Pipe(gun)}=1",
            $"filterByFactionsOr={Pipe(town)}:filterByFactionsExcluded={Pipe(guild)}:objectsToAdd={Pipe(gun)}=2");

        Changes(guard).ShouldBe([Adds(_a)]);
        Changes(hermit).ShouldBe([new DistributeItem(gun.FormKey, Count: 2)]);
        Layer().Problems.ShouldBeEmpty();
    }

    [Fact]
    public void RecipesAreFoundByTheirWorkbenchOrCategoryKeywordAsTheLinesBeforeLeaveIt()
    {
        var chem = _master.Keywords.AddNew("WorkbenchChem");
        var meds = _master.Keywords.AddNew("RecipeMeds");
        var cooking = _master.Keywords.AddNew("WorkbenchCooking");
        var stim = _master.ConstructibleObjects.AddNew("RecipeStim");
        stim.WorkbenchKeyword.SetTo(chem);
        var buffout = _master.ConstructibleObjects.AddNew("RecipeBuffout");
        buffout.Categories = [meds.ToLink()];
        var food = _master.Keywords.AddNew("RecipeFood");
        var gun = _master.Weapons.AddNew("Gun");
        var stew = _master.ConstructibleObjects.AddNew("RecipeStew");
        stew.Categories = [food.ToLink()];
        var tools = _master.Keywords.AddNew("RecipeTools");
        var hammer = _master.ConstructibleObjects.AddNew("RecipeHammer");
        var wrench = _master.ConstructibleObjects.AddNew("RecipeWrench");
        wrench.Categories = [tools.ToLink()];
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableConstructibleObjectPatching=1\n";
        modlist.Files[$"{Root}/constructibleObject/a.ini"] = string.Join('\n',
            $"filterByCobjs={Pipe(stew)}:categoryKeywordsToAdd={Pipe(meds)},{Pipe(gun)}:categoryKeywordsToRemove={Pipe(food)}",
            $"filterByWorkbenchKeywordsOr={Pipe(chem)}:filterByCategoryKeywordsOr={Pipe(meds)}:workbenchKeyword={Pipe(cooking)}",
            $"filterByCategoryKeywordsOr={Pipe(food)}:workbenchKeyword={Pipe(chem)}",
            $"filterByCobjs={Pipe(hammer)},{Pipe(wrench)}:categoryKeywordsToAdd={Pipe(tools)}:categoryKeywordsToRemove={Pipe(tools)}");
        var layer = BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem();
        IEnumerable<Change> Of(IMajorRecordGetter record) => layer.ExpandDeclared(modlist.Context(record)).Select(e => e.Change);

        Of(stim).ShouldBe([new SetLink(RecordLink.WorkbenchKeyword, cooking.FormKey)]);
        Of(buffout).ShouldBe([new SetLink(RecordLink.WorkbenchKeyword, cooking.FormKey)]);
        Of(stew).ShouldBe(
            [new RemoveEntry(RecordList.Categories, food.FormKey), new AddEntry(RecordList.Categories, meds.FormKey), new SetLink(RecordLink.WorkbenchKeyword, cooking.FormKey)],
            ignoreOrder: true);
        Of(hammer).ShouldBe([new AddEntry(RecordList.Categories, tools.FormKey)]);
        Of(wrench).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ARollIsPossibleAtItsChanceAndAFilterLeftUndecidedSaysSoNeitherApplied()
    {
        var human = _master.Races.AddNew("Human");
        var settler = _master.Npcs.AddNew("Settler");
        _modlist.Files[$"{Root}/race/a.ini"] = $"filterByRaces={Pipe(human)}:chance=50:keywordsToAdd={Pipe(_b)}";
        _modlist.Files[$"{Root}/npc/a.ini"] = $"filterByKeywords={Pipe(_a)}:keywordsToAdd={Pipe(_b)}";

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(human)).ShouldBeEmpty();
        layer.ExpandDeclared(_modlist.Context(settler)).ShouldBeEmpty();
        var possible = layer.Matches(_modlist.Context(human)).ShouldHaveSingleItem();
        (possible.Decided, possible.Roll!.Percent).ShouldBe((false, 50));
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("raceKeyword");
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("raceKeyword", StringComparison.Ordinal));
    }

    [Fact]
    public void ASwitchedOffFolderIsNotRead()
    {
        var vest = _master.Armors.AddNew("Vest");
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=0\n";
        _modlist.Files[$"{Root}/armor/a.ini"] = $"keywordsToAdd={Pipe(_a)}";

        Changes(vest).ShouldBeEmpty();
    }
}
