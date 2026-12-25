// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

/// <summary>SkyPatcher's reading and matching as docs/rule-syntax/skypatcher.md maps them from its source.</summary>
public sealed class SkyPatcherRulesTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _a;
    private readonly Keyword _b;
    private readonly TestModlist _modlist;

    public SkyPatcherRulesTests()
    {
        _a = _master.Keywords.AddNew("KwA");
        _b = _master.Keywords.AddNew("KwB");
        _modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = """
            [Patcher]
            iEnableArmorPatching=1
            iEnableWeaponPatching=1
            iEnableMiscPatching=1
            iEnableSoulGemPatching=1
            iEnableConstructibleObjectPatching=1
            iEnableContainerPatching=1
            iEnableOutfitPatching=1
            iEnableFormListPatching=1
            iEnableLeveledListPatching=1
            """;
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private IRuntimeLayer Layer() => BuiltPatchers.Open("skypatcher", _modlist).RuntimeLayers.ShouldHaveSingleItem();

    private IReadOnlyList<Change> Changes(IMajorRecordGetter record) => [.. Layer().ExpandDeclared(_modlist.Context(record)).Select(e => e.Change)];

    private static AddKeyword Adds(Keyword keyword) => new(new KeywordForm(keyword.FormKey));

    private void Tweaks() => _modlist.Binary["SKSE/Plugins/po3_Tweaks.dll"] = [];

    [Fact]
    public void FilesNeedALowerCaseIniAndAPluginNamedFileNeedsThatWholeName()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        _modlist.Files[$"{Root}/armor/a.INI"] = $"filterByArmors={Pipe(helmet)}:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/armor/Skyrim.esm_extra.ini"] = $"filterByArmors={Pipe(helmet)}:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/armor/b.ini.bak"] = $"filterByArmors={Pipe(helmet)}:keywordsToAdd={Pipe(_b)}";

        Changes(helmet).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void PluginGatesAreReadOnlyByArmorWeaponAndAmmo()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        var junk = _master.MiscItems.AddNew("Junk");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"hasPlugins=Missing.esp:filterByArmors={Pipe(helmet)}:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/misc/a.ini"] = $"hasPlugins=Missing.esp:filterByMiscs={Pipe(junk)}:keywordsToAdd={Pipe(_a)}";

        Changes(helmet).ShouldBeEmpty();
        Changes(junk).ShouldBe([Adds(_a)]);
    }

    [Fact]
    public void AFilterKeyAFolderDoesNotReadLeavesTheLineMatchingEverything()
    {
        var junk = _master.MiscItems.AddNew("Junk");
        var gem = _master.SoulGems.AddNew("Gem");
        _modlist.Files[$"{Root}/misc/a.ini"] = $"filterByNameContains=nothing:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/soulGem/a.ini"] = $"filterByKeywords={Pipe(_b)}:keywordsToAdd={Pipe(_a)}";

        Changes(junk).ShouldBe([Adds(_a)]);
        Changes(gem).ShouldBe([Adds(_a)]);
    }

    [Fact]
    public void KeysMatchByTheirEndAndTheFirstOccurrenceWithAValueWins()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        var boots = _master.Armors.AddNew("Boots");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            xfilterByArmors={Pipe(helmet)}:keywordsToAdd=:keywordsToAdd={Pipe(_a)}
            filterByArmors={Pipe(boots)}:Weight=4
            """;

        Changes(helmet).ShouldBe([Adds(_a)]);
        Changes(boots).ShouldBeEmpty();
    }

    [Fact]
    public void NamesMayCrossColonsAndAreTrimmed()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"filterByArmors={Pipe(helmet)}:fullName=~  Iron: Helm ~ ignored";

        Changes(helmet).ShouldBe([new SetName("Iron: Helm")]);
    }

    [Fact]
    public void FormReferencesAreNotTrimmedAndTheHexStopsAtJunk()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        var boots = _master.Armors.AddNew("Boots");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByArmors=Skyrim.esm | {helmet.FormKey.ID:X}:keywordsToAdd={Pipe(_a)}
            filterByArmors={Pipe(boots)}zz:keywordsToAdd={Pipe(_b)}
            """;

        Changes(helmet).ShouldBeEmpty();
        Changes(boots).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void EditorIdFiltersNeedPo3TweaksAndABlankNeedleMatchesEverything()
    {
        var helmet = _master.Armors.AddNew("IronHelmet");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByEditorIdContains=helmet:keywordsToAdd={Pipe(_a)}
            filterByEditorIdContainsExcluded=boots, :keywordsToAdd={Pipe(_b)}
            """;

        Changes(helmet).ShouldBeEmpty();

        Tweaks();
        Changes(helmet).ShouldBe([Adds(_a)]);
    }

    [Fact]
    public void PluginNamesInFilterByModNamesMatchExactly()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByModNames=skyrim.esm:keywordsToAdd={Pipe(_a)}
            filterByModNames=Skyrim.esm:keywordsToAdd={Pipe(_b)}
            """;

        Changes(helmet).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void NumbersReadAsTheirKeysReadThemAndChainInOrder()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        helmet.Weight = 2;
        var boots = _master.Armors.AddNew("Boots");
        var sword = _master.Weapons.AddNew("Sword");
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByArmors={Pipe(helmet)}:value=10.7:weight=5:weightMult=2
            filterByArmors={Pipe(boots)}:damageResist=-3
            """;
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"filterByWeapons={Pipe(sword)}:attackDamage=70000.5";

        Changes(helmet).ShouldBe([new SetField(RecordField.Weight, 10), new SetField(RecordField.Value, 10)], ignoreOrder: true);
        Changes(boots).ShouldBe([new SetField(RecordField.ArmorRating, 0)]);
        Changes(sword).ShouldBe([new SetField(RecordField.Damage, ushort.MaxValue)]);
    }

    [Fact]
    public void WeaponStatsReadInWeaponCppsOrderWithCriticalDamageClampedLikeAttackDamage()
    {
        var sword = _master.Weapons.AddNew("StatSword");
        var axe = _master.Weapons.AddNew("StatAxe");
        _modlist.Files[$"{Root}/weapon/stats.ini"] = $"""
            filterByWeapons={Pipe(sword)}:speedMult=2:speed=1.5:reach=0.75:rangeMin=100:rangeMax=500:stagger=0.5:critDamage=70000.5
            filterByWeapons={Pipe(axe)}:critDamage=-4:critDamageToAdd=6:critPercentMult=2
            """;

        Changes(sword).ShouldBe(
        [
            new SetField(RecordField.CritDamage, ushort.MaxValue),
            new SetField(RecordField.Speed, 3),
            new SetField(RecordField.Reach, 0.75),
            new SetField(RecordField.RangeMin, 100),
            new SetField(RecordField.RangeMax, 500),
            new SetField(RecordField.Stagger, 0.5),
        ], ignoreOrder: true);
        Changes(axe).ShouldBe([new SetField(RecordField.CritDamage, 6), new SetField(RecordField.CritChanceMult, 2)], ignoreOrder: true);
    }

    [Fact]
    public void WhatALineComputesForAWholeNumberIsRoundedAndHeldAsSkyPatcherDoes()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        helmet.Value = 5;
        helmet.ArmorRating = 25.5f;
        var boots = _master.Armors.AddNew("Boots");
        boots.Value = 50;
        var sword = _master.Weapons.AddNew("Sword");
        sword.BasicStats = new WeaponBasicStats { Damage = 10 };
        sword.Critical = new CriticalData { Damage = 7 };
        var mace = _master.Weapons.AddNew("Mace");
        mace.BasicStats = new WeaponBasicStats { Damage = 10 };
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByArmors={Pipe(helmet)}:valueMult=1.1:damageResistMultiply=1.005
            filterByArmors={Pipe(boots)}:valueMult=1.1
            """;
        _modlist.Files[$"{Root}/weapon/a.ini"] = $"""
            filterByWeapons={Pipe(sword)}:attackDamageMult=1.25:critDamageMult=1.5
            filterByWeapons={Pipe(mace)}:attackDamageToAdd=-20
            """;

        Changes(helmet).ShouldBe([new SetField(RecordField.Value, 6), new SetField(RecordField.ArmorRating, 25.62)], ignoreOrder: true);
        // 50 times 1.1 comes out a hair above 55
        Changes(boots).ShouldBe([new SetField(RecordField.Value, 55)]);
        Changes(sword).ShouldBe([new SetField(RecordField.Damage, 12), new SetField(RecordField.CritDamage, 10)], ignoreOrder: true);
        Changes(mace).ShouldBe([new SetField(RecordField.Damage, 0)]);
    }

    [Fact]
    public void ABipedSlotThatIsNoNumberIsDroppedAndANumberThatIsNoSlotIsNeverWorn()
    {
        var cuirass = _master.Armors.AddNew("Cuirass");
        cuirass.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        _modlist.Files[$"{Root}/armor/a.ini"] = $"""
            filterByBipedSlots=2,body:keywordsToAdd={Pipe(_a)}
            filterByBipedSlots=2,99:keywordsToAdd={Pipe(_b)}
            filterByBipedSlots=body:keywordsToAdd={Pipe(_b)}
            """;

        Changes(cuirass).ShouldBe([Adds(_a)]);
    }

    [Fact]
    public void AmmoIsLighterThanItsLimitAsFloatsCompare()
    {
        var arrow = _master.Ammunitions.AddNew("Arrow");
        arrow.Weight = 0.7f;
        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] += "\niEnableAmmoPatching=1\n";
        _modlist.Files[$"{Root}/ammo/a.ini"] = $"""
            filterByWeightLessThan=0.7:keywordsToAdd={Pipe(_a)}
            filterByWeightLessThan=0.71:keywordsToAdd={Pipe(_b)}
            """;

        Changes(arrow).ShouldBe([Adds(_b)]);
    }

    [Fact]
    public void ListsFormListsAndContainersAreReadAndUndecidedSelectionsSaySo()
    {
        var ring = _master.Armors.AddNew("Ring");
        var chest = _master.Containers.AddNew("Chest");
        var outfit = _master.Outfits.AddNew("Outfit");
        var list = _master.FormLists.AddNew("List");
        var loot = _master.LeveledItems.AddNew("Loot");
        _modlist.Files[$"{Root}/container/a.ini"] = $"filterByContainers={Pipe(chest)}:addToContainers={Pipe(ring)}~3";
        _modlist.Files[$"{Root}/outfit/a.ini"] = $"filterByOutfits={Pipe(outfit)}:formsToAdd={Pipe(ring)}";
        _modlist.Files[$"{Root}/formList/a.ini"] = $"filterByFormLists={Pipe(list)}:formsToRemove={Pipe(chest)}:formsToAdd={Pipe(ring)}";
        _modlist.Files[$"{Root}/leveledList/a.ini"] = $"""
            filterByLLs={Pipe(loot)}:addToLLs={Pipe(ring)}~5
            noFilterLL=yes:addToLLs={Pipe(ring)}~9~2
            """;

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(chest)).Select(e => e.Change).ShouldBe([new DistributeItem(ring.FormKey, Count: 3)]);
        layer.ExpandDeclared(_modlist.Context(outfit)).Select(e => e.Change).ShouldBe([new DistributeItem(ring.FormKey)]);
        layer.ExpandDeclared(_modlist.Context(list)).Select(e => e.Change).ShouldBe([new RemoveFromFormList(chest.FormKey), new AddToFormList(ring.FormKey)]);
        layer.ExpandDeclared(_modlist.Context(loot)).Select(e => e.Change).ShouldBe([new DistributeItem(ring.FormKey, 5, 1)]);
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("leveledList/a.ini:2", StringComparison.Ordinal) && p.Contains("entries", StringComparison.Ordinal));
    }

    [Fact]
    public void RecipeKeywordActionsAreKeptButNotApplied()
    {
        var recipe = _master.ConstructibleObjects.AddNew("Recipe");
        _modlist.Files[$"{Root}/constructibleObject/a.ini"] = $"filterByCobjs={Pipe(recipe)}:keywordsToAdd={Pipe(_a)}";

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(recipe)).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("keywordsToAdd", StringComparison.Ordinal));
    }

    [Fact]
    public void LightIsOnUnlessSwitchedOff()
    {
        var lamp = _master.Lights.AddNew("Lamp");
        _modlist.Files[$"{Root}/light/a.ini"] = $"filterByLights={Pipe(lamp)}:radius=512";

        Layer().Problems.Select(p => p.Text).ShouldContain(p => p.Contains("radius", StringComparison.Ordinal));

        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] += "\niEnableLightPatching=0\n";
        Layer().Problems.ShouldBeEmpty();
    }
}
