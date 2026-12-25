// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Flm;

public sealed class FlmRuntimeLayerTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _dawnguard = new(ModKey.FromFileName("Dawnguard.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AddsFormsNamedEveryWayFlmReadsThemSkippingThoseAlreadyInTheListAndLinesWhoseFilterIsUnmet()
    {
        var existing = _master.Armors.AddNew("ExistingArmor");
        var iron = _master.Armors.AddNew("IronHelmet");
        var steel = _master.Armors.AddNew("SteelArmor");
        var byId = _master.Armors.AddNew("ById");
        var gloves = _master.Armors.AddNew("LeatherGloves");
        var copiedA = _master.Armors.AddNew("CopiedA");
        var copiedB = _master.Armors.AddNew("CopiedB");
        var target = List("PS_Target", existing);
        var other = List("PS_Other");
        List("PS_Source", copiedA, copiedB);
        var vampire = _dawnguard.Armors.AddNew("VampireArmor");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _dawnguard);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = $"""
            FormList = PS_Target | IronHelmet, *PS_Source, #Gloves, 0x01{byId.FormKey.ID:X6}~Skyrim.esm, ExistingArmor, ironhelmet
            Group = Gloves|LeatherGloves
            FormList = #Targets|0x02{vampire.FormKey.ID:X6}|+Dawnguard.esm
            FormList = PS_Target|SteelArmor|-Dawnguard.esm
            FormList = PS_Target|SteelArmor|#NeedsDawnguard
            Alias = Targets|PS_Target,PS_Other
            Filter = needsdawnguard|+DAWNGUARD.esm
            FormList = 0x{other.FormKey.ID:X}|SteelArmor
            """;
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();

        Added(layer, modlist, target).ShouldBe([iron.FormKey, copiedA.FormKey, copiedB.FormKey, gloves.FormKey, byId.FormKey, vampire.FormKey, steel.FormKey]);
        Added(layer, modlist, other).ShouldBe([vampire.FormKey, steel.FormKey]);
        layer.Expand(modlist.Context(target)).Select(e => e.Source.Line).ShouldBe([1, 1, 1, 1, 1, 3, 5]);
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void SkipsAFormTheProjectsEditsAlreadyPutInTheList()
    {
        var iron = _master.Armors.AddNew("IronHelmet");
        var steel = _master.Armors.AddNew("SteelArmor");
        var target = List("PS_Target");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = "FormList = PS_Target|IronHelmet,SteelArmor";
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, target) { Edits = [new Edit(target.FormKey, new AddToFormList(iron.FormKey))] });

        layer.Info.Reads.ShouldNotBeNull().ShouldContain("FormList");
        Added(layer, modlist, target).ShouldBe([steel.FormKey]);
    }

    [Fact]
    public void ACopiedListIsCopiedWithWhatTheProjectPutInItButNotWhatFlmAdds()
    {
        var iron = _master.Armors.AddNew("IronHelmet");
        var steel = _master.Armors.AddNew("SteelArmor");
        var gloves = _master.Armors.AddNew("LeatherGloves");
        var source = List("PS_Source", iron);
        var target = List("PS_Target");
        var grouped = List("PS_Grouped");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = """
            Group = Copied|*PS_Source
            FormList = PS_Source|LeatherGloves
            FormList = PS_Target|*PS_Source
            FormList = PS_Grouped|#Copied
            """;
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, source, target, grouped) { Edits = [new Edit(source.FormKey, new AddToFormList(steel.FormKey))] });

        Added(layer, modlist, source).ShouldBe([gloves.FormKey]);
        Added(layer, modlist, target).ShouldBe([iron.FormKey, steel.FormKey]);
        Added(layer, modlist, grouped).ShouldBe([iron.FormKey, steel.FormKey]);
    }

    [Fact]
    public void ReadsLooseDataFolderConfigsInByteOrderThenTheFlmFolderAndAnAliasOnlyFromItsOwnAndLaterFiles()
    {
        var list = List("PS_List");
        var forms = Enumerable.Range(0, 9).Select(i => _master.MiscItems.AddNew($"Form{i}")).ToArray();
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["B_FLM.ini"] = "Alias = Later|PS_List\nFormList = #Later|Form1";
        modlist.Files["A_FLM.ini"] = "FormList = #Later|Form8\nFormList = PS_List|Form0";
        modlist.Files["lower_flm.ini"] = "FormList = PS_List|Form2";
        modlist.Files["C_FLM.INI"] = "FormList = PS_List|Form3";
        modlist.Files["Packed_FLM.ini"] = "FormList = PS_List|Form4";
        modlist.Archived.Add("Packed_FLM.ini");
        modlist.Files["Sub/D_FLM.ini"] = "FormList = PS_List|Form5";
        modlist.Files["FLM/z.ini"] = "FormList = PS_List|Form6";
        modlist.Files["FLM/Sub/y.ini"] = "FormList = PS_List|Form7";
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();

        Added(layer, modlist, list).ShouldBe([forms[0].FormKey, forms[1].FormKey, forms[6].FormKey]);
    }

    [Fact]
    public void AddsAPairToBothListsOrNeitherBeforeAnyFormListLineWhicheverFileItIsIn()
    {
        var seed = _master.Ingredients.AddNew("SeedA");
        var oldSeed = _master.Ingredients.AddNew("SeedOld");
        var lateSeed = _master.Ingredients.AddNew("SeedLate");
        var plant = _master.Florae.AddNew("PlantA");
        _master.Florae.AddNew("PlantB");
        var latePlant = _master.Florae.AddNew("PlantLate");
        var seeds = List("flPlanterPlantableItem", oldSeed);
        var plants = List("flPlanterPlantedFlora");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = "FormList = flPlanterPlantableItem|SeedLate";
        modlist.Files["B_FLM.ini"] = """
            Plant = SeedA|PlantA
            Plant = SeedOld|PlantB
            Plant = SeedA|PlantB
            Plant = SeedLate|PlantLate
            """;
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.Expand(modlist.Context(seeds)).Select(e => (e.Edit.Change, e.Source)).ShouldBe(
        [
            (new AddToFormList(seed.FormKey, new FormListEntry(plants.FormKey, plant.FormKey)), new RuleSource("B_FLM.ini", 1)),
            (new AddToFormList(lateSeed.FormKey, new FormListEntry(plants.FormKey, latePlant.FormKey)), new RuleSource("B_FLM.ini", 4)),
        ]);
        layer.Expand(modlist.Context(plants)).Select(e => e.Edit.Change).ShouldBe(
        [
            new AddToFormList(plant.FormKey, new FormListEntry(seeds.FormKey, seed.FormKey)),
            new AddToFormList(latePlant.FormKey, new FormListEntry(seeds.FormKey, lateSeed.FormKey)),
        ]);
    }

    [Fact]
    public void TellsWhatItCarriesOrLeavesOutWithoutLookingUpAnyFormUntilAListIsExpanded()
    {
        var list = List("PS_List");
        var armor = _master.Armors.AddNew("Kept");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = """
            Collection = OCF_Armor|Armor|SomeKeyword
            FormList = PS_List|Kept, #OCF_Armor, 0x05012345
            FormList = PS_List|zz~Skyrim.esm, Kept
            ModEvent = Ready|PS_List|Kept
            FormList = PS_List|Kept|+Missing.esp&+Other.esp
            """;
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.Problems.Select(p => p.Text).Select(p => p[..p.IndexOf(':', StringComparison.Ordinal)]).ShouldBe(
        [
            "runtime form ID outside the game's masters; depends on load order, not simulated",
            "ID cannot be read by FLM; line excluded",
            "added only when another mod sends the event; not simulated",
        ], ignoreOrder: true);
        modlist.EditorIdLookups.ShouldBe(0);
        layer.Expand(modlist.Context(armor)).ShouldBeEmpty();
        modlist.EditorIdLookups.ShouldBe(0);
        Added(layer, modlist, list).ShouldBe([armor.FormKey]);
        modlist.EditorIdLookups.ShouldBeGreaterThan(0);
    }

    [Theory]
    [InlineData("+Skyrim.esm&+Missing.esm", true)]
    [InlineData("+Skyrim.esm&+Missing.esp", false)]
    [InlineData("+Missing.esm&+Skyrim.esm", false)]
    [InlineData("+Skyrim.esm& +Other.esp", false)]
    [InlineData("+Missing.esp,+Skyrim.esm", true)]
    [InlineData("-Skyrim.esm", false)]
    [InlineData("no plugin named", true)]
    [InlineData("Skyrim.esm", false)]
    [InlineData("", false)]
    public void DecidesPluginFiltersAsFlmSplitsThem(string filter, bool added)
    {
        var list = List("PS_List");
        var armor = _master.Armors.AddNew("Kept");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_FLM.ini"] = $"FormList = PS_List|Kept|{filter}";
        var layer = BuiltPatchers.Open("flm", modlist).RuntimeLayers.ShouldHaveSingleItem();

        Added(layer, modlist, list).ShouldBe(added ? [armor.FormKey] : []);
    }

    private FormList List(string editorId, params IMajorRecordGetter[] items)
    {
        var list = _master.FormLists.AddNew(editorId);
        list.Items.AddRange(items.Select(i => new FormLink<ISkyrimMajorRecordGetter>(i.FormKey)));
        return list;
    }

    private static IEnumerable<FormKey> Added(IRuntimeLayer layer, TestModlist modlist, FormList list) =>
        layer.ExpandDeclared(modlist.Context(list)).Select(e => ((AddToFormList)e.Change).Item);
}
