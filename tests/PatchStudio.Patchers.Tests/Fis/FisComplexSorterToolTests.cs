// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisComplexSorterToolTests
{
    private const string Tool = "M8r Complex Item Sorter/";
    private const string Settings = Tool + "Rules (User)/settings.ini";

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void ComplexSortersOwnPluginsTagAndRunAsTypesAndADataFolderPluginOfTheSameNameReplacesOne()
    {
        var bra = Armor("Gear_Bra");
        _mod.Keywords.AddNew("Kw_Added");
        var modlist = Modlist();
        modlist.EditScripts[Tool + "Plugins/Item Sorter Tags.ini"] = "[Plugin]\nid = cpp_itemSorterTags\ntype = special\nactiveDefault = true\nuseTagSet = FIS1\n[Rules.ARMO.prefilter]\n* = KEEP\n[Rules.ARMO]\n* = bra\n[TagSet.FIS1]\nbra=[Bra]\n";
        modlist.EditScripts[Tool + "Plugins/Marker.ini"] = "[Plugin]\nid = marker\nname = Marker\ntype = pluginRecordModifier\nactiveDefault = false\ntask = Marking\n[Rules.ARMO.prefilter]\n* = KEEP\n[Rules.ARMO]\n* = SPECIAL:AddKeyword:Kw_Added\n";
        modlist.EditScripts[Tool + "Plugins/Replaced.ini"] = "[Plugin]\nid = replaced\nname = Old\ntype = pluginRecordModifier\ntask = Marking\n[Rules.ARMO.prefilter]\n* = KEEP\n[Rules.ARMO]\n* = SPECIAL:AddKeyword:Kw_Added\n";
        modlist.Files["Complex Sorter/Plugins/Replaced.ini"] = "[Plugin]\nid = replaced\nname = New\ntype = pluginRecordModifier\ntask = Other\n";
        var recipes = BuiltPatchers.Open("fis", modlist).Recipes;

        recipes.Single(r => r.Type?.Id == RecipeType.ItemSorting).Suggest(modlist.Context(bra), RecipeAsk.Shown(modlist)).Single().Trait.ShouldBe("fis:Bra");
        var marker = recipes.Single(r => r.Type?.Id == "fis:cs:marker");
        marker.Suggest(modlist.Context(bra), RecipeAsks.Run(modlist)).ShouldBe(
            [new Suggestion("fis:ComplexSorter.Keyword.Kw_Added", "Complex Sorter rule in M8r Complex Item Sorter/Plugins/Marker.ini")]);
        recipes.ShouldNotContain(r => r.Type!.Id == "fis:cs:replaced");
    }

    [Fact]
    public void TheUsersChoicesInComplexSorterSwitchPluginsAndSetTheTagSetAndSettingsOfItsProfile()
    {
        var bra = Armor("Gear_Bra");
        _mod.Keywords.AddNew("Kw_Added");
        var modlist = Modlist();
        modlist.Files["Complex Sorter/Plugins/Off.ini"] = "[Plugin]\nid = off\nactiveDefault = false\n[Rules.ARMO]\n* = bra\n[TagSet.Mine]\nbra=[Bra]\n";
        modlist.Files["Complex Sorter/Plugins/On.ini"] = "[Plugin]\nid = on\nactiveDefault = true\nuseTagSet = FIS\n[Rules.ARMO.beforeAll]\n* = hit\n[TagSet.FIS]\nhit=[Hit]\n";
        modlist.Files["Complex Sorter/Plugins/Marker.ini"] =
            "[Plugin]\nid = marker\nname = Marker\ntype = pluginRecordModifier\ntask = Marking\n[Settings]\nbMark = setting:bool:true:\"Mark\"\nfLevel = setting:int:5:\"Level\"\n"
            + "[Rules.ARMO.prefilter]\n* = KEEP\n[Rules.ARMO]\n$bMark = SPECIAL:AddKeyword:Kw_Added\n";
        modlist.EditScripts[Settings] =
            "[CS_Global]\nSettingsProfile=Mine\n[Settings]\nplugin.off.active=0\n[Mine]\nplugin.off.active=1\nplugin.on.active=0\nplugin.marker.bMark=0\nplugin.marker.fLevel=12\nconfig.sUseTagSet2=\"Mine\"\n";
        var recipes = BuiltPatchers.Open("fis", modlist).Recipes;
        var sorting = recipes.Single(r => r.Type?.Id == RecipeType.ItemSorting);
        var marker = recipes.Single(r => r.Type?.Id == "fis:cs:marker");

        sorting.Suggest(modlist.Context(bra), RecipeAsk.Shown(modlist)).Single().Trait.ShouldBe("fis:Bra");
        sorting.Settings.OfType<ChoiceSetting>().Single().Choices[0].Label.ShouldBe("As set in Complex Sorter (Mine)");
        marker.Settings.ShouldBe([new ToggleSetting("marker:bMark", "Mark", false), new NumberSetting("marker:fLevel", "Level", 12, int.MinValue, int.MaxValue)]);
        marker.Suggest(modlist.Context(bra), RecipeAsks.Run(modlist)).ShouldBeEmpty();
        marker.Suggest(modlist.Context(bra), RecipeAsks.Run(modlist) with { Settings = new Dictionary<string, object> { ["marker:bMark"] = true } }).Single().Trait.ShouldBe("fis:ComplexSorter.Keyword.Kw_Added");
    }

    [Fact]
    public void ComplexSortersOwnTagFilesComeBeforeThePluginsAndTheUsersAfterTheDataFolders()
    {
        var item = Armor("Gear_Item");
        var modlist = Modlist();
        modlist.Files["Complex Sorter/Plugins/Pack.ini"] = "[Plugin]\nid = pack\nactiveDefault = true\nuseTagSet = FIS\n[Rules.ARMO]\nEDID equals Gear_Item = first\n* = second\n[TagSet.FIS]\nsecond=[Hit]\n";
        modlist.EditScripts[Tool + "Rules (Default)/tags.ini"] = "[FIS]\nfirst=[Hit]\nsecond=[Bra]\n";

        Tag(modlist, item).ShouldBe("Hit");
        modlist.EditScripts[Tool + "Rules (User)/tags.ini"] = "[FIS2]\nfirst=[Bra]\n";
        Tag(modlist, item).ShouldBe("Bra");
    }

    [Fact]
    public void WithComplexSortersOwnItemSortingPluginARecordNoPrefilterKeepsIsNotTagged()
    {
        var item = Armor("Gear_Item");
        var modlist = Modlist();
        modlist.Files["Complex Sorter/Plugins/Pack.ini"] = "[Plugin]\nid = pack\nactiveDefault = true\nuseTagSet = FIS\n[Rules.ARMO]\n* = hit\n[TagSet.FIS]\nhit=[Hit]\n";

        Tag(modlist, item).ShouldBe("Hit");
        modlist.EditScripts[Tool + "Plugins/Item Sorter Tags.ini"] = "[Plugin]\nid = cpp_itemSorterTags\ntype = special\nactiveDefault = true\n[Rules.ARMO.prefilter]\nEDID equals Other = KEEP\n";
        Tag(modlist, item).ShouldNotBe("Hit");
    }

    private static string? Tag(TestModlist modlist, Armor item) =>
        BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == RecipeType.ItemSorting).Suggest(modlist.Context(item), RecipeAsk.Shown(modlist)).SingleOrDefault()?.Trait["fis:".Length..];

    private Armor Armor(string editorId)
    {
        var armor = _mod.Armors.AddNew(editorId);
        armor.Name = "Gear";
        armor.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([36]) };
        return armor;
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Hit" icon="I.Hit" /><tag keyword="Bra" icon="I.Bra" /></tags></TagConfiguration>""";
        return modlist;
    }
}
