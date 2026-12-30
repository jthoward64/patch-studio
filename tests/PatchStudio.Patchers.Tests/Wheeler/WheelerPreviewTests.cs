// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Wheeler;

public sealed class WheelerPreviewTests
{
    private const string Folder = "SKSE/Plugins/Wheeler/resources/icons_custom";

    private readonly SkyrimMod _items = new(ModKey.FromFileName("Items.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AFormIconWinsThenTheFirstKeywordIconInOrdinalOrder()
    {
        var sword = _items.Weapons.AddNew("Sword");
        var plain = _items.Weapons.AddNew("Plain");
        var bare = _items.Weapons.AddNew("Bare");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _items);
        modlist.Files["SKSE/Plugins/wheeler.dll"] = "";
        foreach (var name in new[]
        {
            $"FID_Items.esp_0x{sword.FormKey.ID:X}.svg",
            "KWD_WeapTypeSword.svg",
            "KWD_WeapMaterialIron.svg",
            "KWD_Archived.svg",
            "KWD_WeapTypeDagger.SVG",
            "deeper/KWD_WeapTypeMace.svg",
            "FID_Missing.esp_0x800.svg",
        })
        {
            modlist.Files[$"{Folder}/{name}"] = "<svg/>";
        }
        modlist.Archived.Add($"{Folder}/KWD_Archived.svg");
        var preview = BuiltPatchers.Open("wheeler", modlist).Previews.ShouldHaveSingleItem();

        preview.Show(Effective(modlist, modlist.Context(sword), "WeapTypeSword")).ShouldHaveSingleItem().Value.ShouldBe($"FID_Items.esp_0x{sword.FormKey.ID:X}.svg");
        var row = preview.Show(Effective(modlist, modlist.Context(plain), "weaptypesword", "WeapMaterialIron", "Archived", "WeapTypeDagger", "WeapTypeMace")).ShouldHaveSingleItem();
        row.Value.ShouldBe("KWD_WeapMaterialIron.svg");
        row.Icon.ShouldBe(new PreviewIcon("SKSE/Plugins/Wheeler/resources/icons_custom/KWD_WeapMaterialIron.svg"));
        preview.Show(Effective(modlist, modlist.Context(bare), "Archived", "WeapTypeDagger")).ShouldHaveSingleItem().Value.ShouldBe("Wheeler's default icon for this item type");
    }

    [Fact]
    public void AFormIconWhoseIdIsTooLargeForItsPluginNamesNoRecordOfItAsWheelerLooksItUpUnmasked()
    {
        var sword = _items.Weapons.AddNew("Sword");
        var light = new SkyrimMod(ModKey.FromFileName("Light.esl"), SkyrimRelease.SkyrimSE);
        var dagger = new Weapon(new FormKey(light.ModKey, 0x1800), SkyrimRelease.SkyrimSE) { EditorID = "Dagger" };
        light.Weapons.Add(dagger);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _items, light);
        modlist.Files["SKSE/Plugins/wheeler.dll"] = "";
        modlist.Files[$"{Folder}/FID_Items.esp_0x2A{sword.FormKey.ID:X6}.svg"] = "<svg/>";
        modlist.Files[$"{Folder}/FID_Light.esl_0x1800.svg"] = "<svg/>";

        var preview = BuiltPatchers.Open("wheeler", modlist).Previews.ShouldHaveSingleItem();

        preview.Show(Effective(modlist, modlist.Context(sword))).ShouldHaveSingleItem().Value.ShouldBe("Wheeler's default icon for this item type");
        preview.Show(Effective(modlist, modlist.Context(dagger))).ShouldHaveSingleItem().Value.ShouldBe("Wheeler's default icon for this item type");
    }

    [Fact]
    public void AFormIconNameWithSvgBeforeItsIdTakesTheRestOfTheNameAsTheIdAsWheelerDoes()
    {
        var odd = new SkyrimMod(ModKey.FromFileName("Odd.svg.esp"), SkyrimRelease.SkyrimSE);
        var sword = odd.Weapons.AddNew("Sword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _items, odd);
        modlist.Files["SKSE/Plugins/wheeler.dll"] = "";
        modlist.Files[$"{Folder}/FID_a.svg_0x1.svg"] = "<svg/>";
        modlist.Files[$"{Folder}/FID_Odd.svg.esp_0x{sword.FormKey.ID:X}.svg"] = "<svg/>";

        var preview = BuiltPatchers.Open("wheeler", modlist).Previews.ShouldHaveSingleItem();

        preview.Show(Effective(modlist, modlist.Context(sword))).ShouldHaveSingleItem().Value.ShouldBe($"FID_Odd.svg.esp_0x{sword.FormKey.ID:X}.svg");
    }

    private static EffectiveContext Effective(TestModlist modlist, IRecordContext record, params string[] keywords) =>
        EffectiveWith.Keywords(record, modlist, keywords.Select(k => new RuntimeKeyword(k)));
}
