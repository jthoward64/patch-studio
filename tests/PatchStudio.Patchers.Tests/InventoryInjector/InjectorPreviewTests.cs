// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.InventoryInjector;

public sealed class InjectorPreviewTests
{
    private readonly SkyrimMod _skyui = new(ModKey.FromFileName("SkyUI_SE.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _first = new(ModKey.FromFileName("First.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _second = new(ModKey.FromFileName("Second.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AppliesRulesInLoadOrderOnTopOfSkyUIAndTranslatesWhatTheyAssign()
    {
        var longsword = _first.Keywords.AddNew("OCF_WeapTypeLongsword2H");
        var blade = _first.Weapons.AddNew("Blade");
        blade.Data = new WeaponData { AnimationType = WeaponAnimationType.TwoHandSword };
        blade.Keywords = [longsword.ToLink()];
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            // comments and trailing commas parse, as jsoncpp allows
            { "rules": [
              { "match": { "formType": "Weapon", "keywords": ["OCF_WeapTypeLongsword2H"] },
                "assign": { "subTypeDisplay": "$ItemWeaponLongsword", "iconLabel": "weapon_sword", "iconColor": "#a0b0c0", } },
              { "match": { "formType": "Weapon", "subType": "Greatsword" }, "assign": { "materialDisplay": "Steel" } },
            ] }
            """;
        modlist.Files["SKSE/Plugins/InventoryInjector/Second.json"] = /*lang=json*/ """
            { "rules": [ { "match": { "keywords": "OCF_WeapTypeLongsword2H" }, "assign": { "materialDisplay": "Mithril" } } ] }
            """;
        modlist.Binary["Interface/Translations/First_english.txt"] = TestModlist.Utf16("$ItemWeaponLongsword\tLongsword\r\n");

        var rows = Preview(modlist).Show(Effective(modlist, modlist.Context(blade), blade.Keywords));

        rows.Select(r => (r.Label, r.Value)).ShouldBe(
            [("Type", "Longsword"), ("Material", "Mithril"), ("Icon", "weapon_sword"), ("Icon colour", "#A0B0C0")]);
        rows[0].Source.ShouldBe("First.json rule 1, $ItemWeaponLongsword translation from First_english.txt (first plugin file defining it)");
        rows[1].Source.ShouldBe("Second.json rule 1");
        rows[2].Source.ShouldBe("SkyUI's item icons, First.json rule 1");
        rows[2].Icon.ShouldBe(new PreviewIcon("Interface/skyui/icons_item_psychosteve.swf", "weapon_sword", 0xA0B0C0));
    }

    [Fact]
    public void AnAssignedSubTypeIsMatchedByLaterRulesAndWarhammerKeepsItsDisplay()
    {
        var axe = _first.Weapons.AddNew("Axe");
        axe.Data = new WeaponData { AnimationType = WeaponAnimationType.TwoHandAxe };
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            { "rules": [
              { "match": { "formType": "Weapon", "subType": "Battleaxe" }, "assign": { "subType": "Warhammer" } },
              { "match": { "formType": "Weapon", "subType": "Warhammer" }, "assign": { "materialDisplay": "Hammered" } }
            ] }
            """;

        var rows = Preview(modlist).Show(Effective(modlist, modlist.Context(axe), []));

        rows.Select(r => (r.Label, r.Value)).ShouldBe([("Material", "Hammered")]);
    }

    [Fact]
    public void ReportsRulesThatTestWhatThePreviewDoesNotModelOnlyWhenTheRestHolds()
    {
        var hood = _first.Armors.AddNew("Hood");
        hood.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.Clothing, FirstPersonFlags = BipedObjectFlag.Hair };
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            { "rules": [
              { "match": { "formType": "Armor", "value": { "min": 10 } }, "assign": { "subTypeDisplay": "Pricey" } },
              { "match": { "formType": "Armor", "keywords": "Missing", "weight": 1 }, "assign": { "subTypeDisplay": "Never" } },
              { "match": { "formType": "Spell", "school": "Alteration" }, "assign": { "subTypeDisplay": "Spell" } }
            ] }
            """;

        var row = Preview(modlist).Show(Effective(modlist, modlist.Context(hood), [])).ShouldHaveSingleItem();

        row.Label.ShouldBe("Not previewed");
        row.Value.ShouldBe("1 rule");
        row.Source.ShouldBe("First.json rule 1 tests value");
    }

    [Fact]
    public void KeywordRulesForArmorOrWeaponsBecomeTraits()
    {
        var circlet = _first.Keywords.AddNew("ClothingCirclet");
        _first.Keywords.AddNew("MagicSchoolAlteration");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            { "rules": [
              { "match": { "formType": "Armor", "keywords": "ClothingCirclet" }, "assign": { "subTypeDisplay": "Circlet" } },
              { "match": { "formType": "Spell", "keywords": "MagicSchoolAlteration" }, "assign": { "iconLabel": "x" } },
              { "match": { "formType": "Armor", "keywords": "ClothingCirclet", "weightClass": "Light" }, "assign": { "iconLabel": "y" } }
            ] }
            """;

        var trait = BuiltPatchers.Open("inventoryinjector", modlist).Traits.ShouldHaveSingleItem();

        trait.Info.Name.ShouldBe("ClothingCirclet");
        trait.Info.DisplayName.ShouldBe("Circlet (ClothingCirclet)");
        var hat = _first.Armors.AddNew("Hat");
        trait.Expand(modlist.Context(hat)).ShouldBe([new Edit(hat.FormKey, new AddKeyword(new KeywordForm(circlet.FormKey)))]);
    }

    [Fact]
    public void EachKeywordOfAnAnyOfIsATraitAndOneWithOtherTestsAppliesOnlyWhereThoseHold()
    {
        _first.Keywords.AddNew("ArmorMaterialIron");
        _first.Keywords.AddNew("ArmorMaterialSteel");
        _first.Keywords.AddNew("ArmorMaterialLeather");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            { "rules": [
              { "match": { "formType": "Armor", "keywords": { "anyOf": ["ArmorMaterialIron", "ArmorMaterialSteel"] } }, "assign": { "materialDisplay": "Iron or Steel" } },
              { "match": { "formType": "Armor", "keywords": ["ArmorMaterialLeather"], "weightClass": "Light" }, "assign": { "materialDisplay": "Leather" } }
            ] }
            """;
        var heavy = _first.Armors.AddNew("Plate");
        heavy.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor };
        var light = _first.Armors.AddNew("Jerkin");
        light.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.LightArmor };

        var traits = BuiltPatchers.Open("inventoryinjector", modlist).Traits.ToDictionary(t => t.Info.Name);

        traits.Keys.ShouldBe(["ArmorMaterialIron", "ArmorMaterialSteel", "ArmorMaterialLeather"], ignoreOrder: true);
        traits["ArmorMaterialSteel"].AppliesTo(modlist.Context(heavy)).ShouldBeTrue();
        traits["ArmorMaterialLeather"].AppliesTo(modlist.Context(light)).ShouldBeTrue();
        traits["ArmorMaterialLeather"].AppliesTo(modlist.Context(heavy)).ShouldBeFalse();
    }

    [Fact]
    public void ATraitWithOtherTestsReadsARecordAgainOnceItChangesInPlace()
    {
        _first.Keywords.AddNew("ClothingTagged");
        _first.Keywords.AddNew("ClothingOther");
        var vendor = _first.Keywords.AddNew("VendorItemClothing");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            { "rules": [
              { "match": { "formType": "Armor", "keywords": ["ClothingTagged"], "weightClass": "Clothing" }, "assign": { "materialDisplay": "Cloth" } },
              { "match": { "formType": "Armor", "keywords": ["ClothingOther"], "weightClass": "Clothing" }, "assign": { "materialDisplay": "Other cloth" } }
            ] }
            """;
        var robe = _first.Armors.AddNew("Robe");
        var traits = BuiltPatchers.Open("inventoryinjector", modlist).Traits.ToDictionary(t => t.Info.Name);
        var changing = new EffectiveContext(modlist.Context(robe), modlist);

        (traits["ClothingTagged"].AppliesTo(changing), traits["ClothingOther"].AppliesTo(changing)).ShouldBe((false, false));
        changing.Apply(new AddKeyword(new KeywordForm(vendor.FormKey)));

        (traits["ClothingTagged"].AppliesTo(changing), traits["ClothingOther"].AppliesTo(changing)).ShouldBe((true, true));
    }

    [Fact]
    public void ATraitForArmorAndWeaponsKnowsWhichTheLoadOrderUsesItsKeywordOn()
    {
        var iron = _first.Keywords.AddNew("WeapMaterialIron");
        _first.Weapons.AddNew("IronSword").Keywords = [iron.ToLink()];
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            { "rules": [ { "match": { "keywords": "WeapMaterialIron" }, "assign": { "materialDisplay": "Iron" } } ] }
            """;

        var trait = BuiltPatchers.Open("inventoryinjector", modlist).Traits.ShouldHaveSingleItem();

        trait.UsedOn.ShouldBe(["Weapon"]);
    }

    [Fact]
    public void LaysOutTraitsBySubsectionOfWhatTheirRulesShowWithLongOnesAsLists()
    {
        var types = Enumerable.Range(0, 9).Select(i => _first.Keywords.AddNew($"Type{i}").EditorID!).ToList();
        string[] materials = [_first.Keywords.AddNew("Mat0").EditorID!, _first.Keywords.AddNew("Mat1").EditorID!];
        var modlist = Modlist();
        var rules = types.Select(t => $$"""{ "match": { "formType": "Armor", "keywords": "{{t}}" }, "assign": { "subTypeDisplay": "{{t}}" } }""")
            .Concat(materials.Select(m => $$"""{ "match": { "formType": "Armor", "keywords": "{{m}}" }, "assign": { "materialDisplay": "{{m}}" } }"""));
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = $$"""{ "rules": [ {{string.Join(",", rules)}} ] }""";

        var layout = BuiltPatchers.Open("inventoryinjector", modlist).Layout.ShouldBeOfType<TraitSection>();

        layout.Children.Select(c => (c.Name, c.ShouldBeOfType<TraitSection>().Card, c.ShouldBeOfType<TraitSection>().Children.ShouldHaveSingleItem().GetType().Name))
            .ShouldBe([("Item type", true, nameof(TraitList)), ("Material", true, nameof(TraitCheckboxes))]);
        layout.Children.SelectMany(TraitLayouts.Traits).ShouldBe([.. types, .. materials]);
    }

    [Fact]
    public void OpensOnlyWithTheDllAndSkyUISayingWhichIsMissing()
    {
        BuiltPatchers.Get("inventoryinjector").Open(new TestModlist(GameRelease.SkyrimSE, _skyui, _first), NullLogger.Instance).Reason.ShouldBe("Needs Inventory Injector");
        var withoutSkyUI = new TestModlist(GameRelease.SkyrimSE, _first);
        withoutSkyUI.Files["SKSE/Plugins/InventoryInjector.dll"] = "";
        BuiltPatchers.Get("inventoryinjector").Open(withoutSkyUI, NullLogger.Instance).Reason.ShouldBe("Needs SkyUI");
    }

    [Fact]
    public void DescribesFilesItCannotReadAndThoseNoActivePluginNames()
    {
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = "{ \"rules\": [ }";
        modlist.Files["SKSE/Plugins/InventoryInjector/Inactive.json"] = "{}";

        var description = Preview(modlist).Info.Description!;

        description.ShouldContain("First.json: cannot be parsed");
        description.ShouldContain("Not applied, because no active plugin has a matching name: Inactive.json");
    }

    [Fact]
    public void WithoutTheFrameworkOffersTheRulesTraitsOnlyWhenMissingModsAreOfferedAndThereAreRules()
    {
        _first.Keywords.AddNew("ClothingCirclet");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _first) { OffersMissing = true };
        BuiltPatchers.Get("inventoryinjector").Open(modlist, NullLogger.Instance).Reason.ShouldBe("Needs SkyUI and Inventory Injector");
        modlist.Files["SKSE/Plugins/InventoryInjector/First.json"] = /*lang=json*/ """
            { "rules": [ { "match": { "formType": "Armor", "keywords": "ClothingCirclet" }, "assign": { "subTypeDisplay": "Circlet" } } ] }
            """;

        var session = BuiltPatchers.Open("inventoryinjector", modlist);

        session.Traits.ShouldHaveSingleItem().Info.Missing.ShouldBe("SkyUI and Inventory Injector");
        session.Previews.ShouldBeEmpty();
        modlist.OffersMissing = false;
        BuiltPatchers.Get("inventoryinjector").Open(modlist, NullLogger.Instance).Reason.ShouldBe("Needs SkyUI and Inventory Injector");
    }

    private static EffectiveContext Effective(TestModlist modlist, IRecordContext record, IEnumerable<IFormLinkGetter<IKeywordGetter>>? keywords) =>
        EffectiveWith.Keywords(record, modlist, (keywords ?? []).Select(k => new KeywordForm(k.FormKey)));

    private static IRecordPreview Preview(TestModlist modlist) => BuiltPatchers.Open("inventoryinjector", modlist).Previews.ShouldHaveSingleItem();

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyui, _first, _second);
        modlist.Files["SKSE/Plugins/InventoryInjector.dll"] = "";
        return modlist;
    }
}
