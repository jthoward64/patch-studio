// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.CraftingCategories;

public sealed class CraftingPreviewTests
{
    private readonly SkyrimMod _skyui = new(ModKey.FromFileName("SkyUI_SE.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _first = new(ModKey.FromFileName("First.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _second = new(ModKey.FromFileName("Second.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void TheLastNamedSectionWithAKeywordWinsThenItsLastNamedCategory()
    {
        var steel = _first.Keywords.AddNew("ArmorMaterialSteel");
        var heavy = _first.Keywords.AddNew("ArmorHeavy");
        var cuirass = _first.Armors.AddNew("Cuirass");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/CraftingCategories/First.json"] = /*lang=json*/ """
            { "sections": { "$ARMOR": { "keywords": ["armorheavy"], "priority": 5 } },
              "categories": { "Steel": { "section": "$ARMOR", "keywords": ["ArmorMaterialSteel"] } } }
            """;
        modlist.Files["SKSE/Plugins/CraftingCategories/Second.json"] = /*lang=json*/ """
            { "sections": { "Heavy Gear": { "keywords": ["ArmorHeavy"], "priority": 500 } } }
            """;
        modlist.Binary["Interface/Translations/First_english.txt"] = TestModlist.Utf16("$ARMOR\tArmour\r\n");
        var preview = Preview(modlist);

        var rows = preview.Show(Effective(modlist, modlist.Context(cuirass), steel.FormKey, heavy.FormKey));

        rows.Select(r => (r.Label, r.Value)).ShouldBe([("Section", "Heavy Gear"), ("Category", "$Other"), ("Priority", "100")]);

        modlist.Files.Remove("SKSE/Plugins/CraftingCategories/Second.json");
        rows = Preview(modlist).Show(Effective(modlist, modlist.Context(cuirass), steel.FormKey, heavy.FormKey));

        rows.Select(r => (r.Label, r.Value)).ShouldBe([("Section", "Armour"), ("Category", "Steel"), ("Priority", "5")]);
        rows[0].Source.ShouldBe("armorheavy; $ARMOR translation from First_english.txt (first plugin file defining it)");
    }

    [Fact]
    public void ASectionNamedOnlyByACategoryHasNoLabelAndItemsWithoutKeywordsGoToMisc()
    {
        var gem = _first.Keywords.AddNew("VendorItemGem");
        var ring = _first.Armors.AddNew("Ring");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/CraftingCategories/First.json"] = /*lang=json*/ """
            { "categories": { "Gems": { "section": "Jewels", "keywords": ["VendorItemGem"] } } }
            """;
        var preview = Preview(modlist);

        preview.Show(Effective(modlist, modlist.Context(ring), gem.FormKey)).Select(r => r.Value).ShouldBe(["$MISC", "$Other", "200"]);
    }

    [Fact]
    public void LabelsTranslateFromTheFirstPluginsFileThenFromFilesAnSksePluginReadsItself()
    {
        FormKey[] keywords = [_first.Keywords.AddNew("KA").FormKey, _first.Keywords.AddNew("KB").FormKey, _first.Keywords.AddNew("KC").FormKey];
        var item = _first.Armors.AddNew("Item");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/CraftingCategories/First.json"] = /*lang=json*/ """
            { "sections": { "$Shared": { "keywords": ["KA"] }, "$Only": { "keywords": ["KB"] }, "$Plain": { "keywords": ["KC"] } } }
            """;
        modlist.Binary["Interface/Translations/Second_english.txt"] = TestModlist.Utf16("$Shared\tTwo\r\n");
        modlist.Binary["Interface/Translations/First_english.txt"] = TestModlist.Utf16("$shared\tOne\r\n");
        modlist.Binary["Interface/Translations/Dll_english.txt"] = TestModlist.Utf16("$Shared\tDll\r\n$Only\tFrom the DLL\r\n");
        modlist.Files["Interface/Translations/Utf8_english.txt"] = "$Plain\tNever read\n";
        var preview = Preview(modlist);
        string Section(FormKey keyword) => preview.Show(Effective(modlist, modlist.Context(item), keyword))[0].Value;

        Section(keywords[0]).ShouldBe("One");
        Section(keywords[1]).ShouldBe("From the DLL");
        Section(keywords[2]).ShouldBe("$Plain");
    }

    [Fact]
    public void LabelsTranslateInTheGamesLanguage()
    {
        var keyword = _first.Keywords.AddNew("KA").FormKey;
        var item = _first.Armors.AddNew("Item");
        var modlist = Modlist();
        modlist.Language = "FRENCH";
        modlist.Files["SKSE/Plugins/CraftingCategories/First.json"] = /*lang=json*/ """
            { "sections": { "$Armor": { "keywords": ["KA"] } } }
            """;
        modlist.Binary["Interface/Translations/First_english.txt"] = TestModlist.Utf16("$Armor\tArmor\r\n");
        modlist.Binary["Interface/Translations/First_french.txt"] = TestModlist.Utf16("$Armor\tArmure\r\n");

        Preview(modlist).Show(Effective(modlist, modlist.Context(item), keyword))[0].Value.ShouldBe("Armure");
    }

    [Fact]
    public void DescribesFilesItCannotReadOrPlace()
    {
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/CraftingCategories/First.json"] = "{ \"sections\": { ] }";
        modlist.Files["SKSE/Plugins/CraftingCategories/Inactive.json"] = "{}";

        var description = Preview(modlist).Info.Description!;

        description.ShouldContain("First.json cannot be parsed");
        description.ShouldContain("Not applied, because no active plugin has a matching name: Inactive.json");
    }

    private static EffectiveContext Effective(TestModlist modlist, IRecordContext record, params FormKey[] keywords) =>
        EffectiveWith.Keywords(record, modlist, keywords.Select(k => new KeywordForm(k)));

    private static IRecordPreview Preview(TestModlist modlist) => BuiltPatchers.Open("craftingcategories", modlist).Previews.ShouldHaveSingleItem();

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyui, _first, _second);
        modlist.Files["SKSE/Plugins/CraftingCategories.dll"] = "";
        return modlist;
    }
}
