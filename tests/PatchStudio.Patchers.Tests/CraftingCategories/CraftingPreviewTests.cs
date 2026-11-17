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
        modlist.Files["Interface/Translations/Mine_english.txt"] = "﻿$ARMOR\tArmour\n";
        var preview = Preview(modlist);

        var rows = preview.Show(modlist.Context(cuirass), Effective(steel.FormKey, heavy.FormKey));

        rows.Select(r => (r.Label, r.Value)).ShouldBe([("Section", "Heavy Gear"), ("Category", "$Other"), ("Priority", "100")]);

        modlist.Files.Remove("SKSE/Plugins/CraftingCategories/Second.json");
        rows = Preview(modlist).Show(modlist.Context(cuirass), Effective(steel.FormKey, heavy.FormKey));

        rows.Select(r => (r.Label, r.Value)).ShouldBe([("Section", "Armour"), ("Category", "Steel"), ("Priority", "5")]);
        rows[0].Source.ShouldBe("armorheavy; $ARMOR translated by Mine_english.txt");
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

        preview.Show(modlist.Context(ring), Effective(gem.FormKey)).Select(r => r.Value).ShouldBe(["$MISC", "$Other", "200"]);
    }

    [Fact]
    public void DescribesFilesItCannotReadOrPlace()
    {
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/CraftingCategories/First.json"] = "{ \"sections\": { ] }";
        modlist.Files["SKSE/Plugins/CraftingCategories/Inactive.json"] = "{}";

        var description = Preview(modlist).Info.Description!;

        description.ShouldContain("First.json does not parse");
        description.ShouldContain("Not applied, since no active plugin has their names: Inactive.json");
    }

    private static EffectiveRecord Effective(params FormKey[] keywords) =>
        new(keywords.Select(k => (KeywordRef)new KeywordForm(k)).ToHashSet(), null, new Dictionary<RecordField, double>());

    private static IRecordPreview Preview(TestModlist modlist) => Patchers.Open("craftingcategories", modlist).Previews.ShouldHaveSingleItem();

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyui, _first, _second);
        modlist.Files["SKSE/Plugins/CraftingCategories.dll"] = "";
        return modlist;
    }
}
