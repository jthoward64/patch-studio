// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kid;

public sealed class KidRuntimeLayerTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AddsKeywordsAsTheInstalledRulesDo()
    {
        var heavy = _master.Keywords.AddNew("ArmorHeavy");
        var light = _master.Keywords.AddNew("ArmorLight");
        var marker = _master.Keywords.AddNew("Marker");
        var iron = Armor("IronHelmet", "Iron Helmet", ArmorType.HeavyArmor, light);
        var bikini = Armor("SteelBikini", "Steel Bikini", ArmorType.LightArmor);
        var leather = Armor("LeatherHelmet", "Leather Helmet", ArmorType.LightArmor, light);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = $"""
            ; comment
            Keyword = Marker|Armor|0x{iron.FormKey.ID:X}~Skyrim.esm|NONE|100
            Keyword = PS_Created|Armor|Marker
            Keyword = PS_Chained|Armor|PS_Created
            Keyword = PS_IronAndLight|Armor|ArmorLight,*iron
            Keyword = PS_Swim|Armor|*bikini
            Keyword = PS_Heavy|Armor|NONE|HEAVY
            Keyword = PS_Maybe|Armor|NONE|NONE|50
            Keyword = PS_Dead|Clothing|NONE
            ExclusiveGroup = Weights|ArmorHeavy,ArmorLight
            Keyword = ArmorHeavy|Armor|*helmet
            """;
        modlist.Files["Sub/B_KID.ini"] = "Keyword = PS_Ignored|Armor|NONE";
        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        Added(layer, modlist.Context(iron)).ShouldBe(["Marker", "PS_Created", "PS_IronAndLight", "PS_Heavy", "PS_Chained"], ignoreOrder: true);
        Added(layer, modlist.Context(bikini)).ShouldBe(["PS_Swim"]);
        layer.Expand(modlist.Context(bikini)).ShouldHaveSingleItem().Source.ShouldBe(new RuleSource("A_KID.ini", 6));
        Added(layer, modlist.Context(leather)).ShouldBeEmpty();
        layer.Problems.ShouldHaveSingleItem().ShouldStartWith("a chance roll");
        marker.FormKey.ShouldNotBe(heavy.FormKey);

        IEnumerable<string> Added(IRuntimeLayer l, IRecordContext r) => l.ExpandDeclared(r).Select(e => e.Change).Cast<AddKeyword>().Select(a => a.Keyword switch
        {
            KeywordForm form => modlist.KeywordEditorId(form.FormKey)!,
            RuntimeKeyword runtime => runtime.EditorId,
            _ => "",
        });
    }

    [Fact]
    public void ALineWhoseOnlyEntryNamesAPluginNotLoadedIsSkippedAndTheRestStillApply()
    {
        var helmet = Armor("Helmet", "Helmet", ArmorType.LightArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = """
            Keyword = PS_Bad|Armor|0x800~f*#@ Doll.esp
            Keyword = PS_FromPlugin|Armor|skyrim.esm
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBe([new Edit(helmet.FormKey, new AddKeyword(new RuntimeKeyword("PS_FromPlugin")))]);
        layer.Problems.ShouldHaveSingleItem().ShouldStartWith("invalid or missing filters");
    }

    [Fact]
    public void AModelEntryMatchesTheModelOfRecordsTheGameKeepsOneForAsKidSanitizesTheEntry()
    {
        var meal = _master.MiscItems.AddNew("HomeCookedMeal");
        meal.Model = new Model { File = "Clutter\\HomeCookMesh\\HomeCookedMeal01.nif" };
        var bowl = _master.MiscItems.AddNew("Bowl");
        bowl.Model = new Model { File = "Clutter\\HomeCookMesh\\Bowl01.nif" };
        var helmet = Armor("Helmet", "Helmet", ArmorType.LightArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = """
            Keyword = PS_Meal|Misc Item|Data/Meshes//Clutter/HomeCookMesh/HomeCookedMeal01.NIF
            Keyword = PS_Cook|Misc Item|*homecookmesh\bowl01.nif
            Keyword = PS_Helmet|Armor|*.nif
            Keyword = PS_Lead|Misc Item|\\\\x\\meshes\\y\\Meshes\\clutter\\homecookmesh\\homecookedmeal01.nif
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(meal)).Select(e => e.Change).ShouldBe([new AddKeyword(new RuntimeKeyword("PS_Lead")), new AddKeyword(new RuntimeKeyword("PS_Meal"))], ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(bowl)).Select(e => e.Change).ShouldBe([new AddKeyword(new RuntimeKeyword("PS_Cook"))]);
        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void AllHexTextIsAFormIdOnlyWithAPrefix()
    {
        var helmet = Armor("Helmet", "Helmet", ArmorType.LightArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files["A_KID.ini"] = """
            Keyword = Bee|Armor|NONE
            Keyword = 0xBee|Armor|NONE
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBe([new Edit(helmet.FormKey, new AddKeyword(new RuntimeKeyword("Bee")))]);
        layer.Problems.ShouldHaveSingleItem().ShouldContain("runtime form ID");
    }

    [Fact]
    public void AWholeEditorIdOrNameMatchesWhateverItsCase()
    {
        var helmet = Armor("IronHelmet", "Iron Helmet", ArmorType.HeavyArmor);
        var boots = Armor("IronBoots", "Iron Boots", ArmorType.HeavyArmor);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary["SKSE/Plugins/po3_Tweaks.dll"] = [];
        modlist.Files["A_KID.ini"] = """
            Keyword = PS_ById|Armor|IRONHELMET
            Keyword = PS_ByName|Armor|iron boots
            Keyword = PS_Part|Armor|Iron
            """;

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(helmet)).ShouldBe([new Edit(helmet.FormKey, new AddKeyword(new RuntimeKeyword("PS_ById")))]);
        layer.ExpandDeclared(modlist.Context(boots)).ShouldBe([new Edit(boots.FormKey, new AddKeyword(new RuntimeKeyword("PS_ByName")))]);
    }

    private Armor Armor(string editorId, string name, ArmorType type, params Keyword[] keywords)
    {
        var armor = _master.Armors.AddNew(editorId);
        armor.Name = name;
        armor.BodyTemplate = new BodyTemplate { ArmorType = type };
        armor.Keywords = [.. keywords.Select(k => k.ToLink())];
        return armor;
    }
}
