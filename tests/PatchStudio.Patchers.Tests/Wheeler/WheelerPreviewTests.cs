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

        preview.Show(modlist.Context(sword), Effective("WeapTypeSword")).ShouldHaveSingleItem().Value.ShouldBe($"FID_Items.esp_0x{sword.FormKey.ID:X}.svg");
        var row = preview.Show(modlist.Context(plain), Effective("weaptypesword", "WeapMaterialIron", "Archived", "WeapTypeDagger", "WeapTypeMace")).ShouldHaveSingleItem();
        row.Value.ShouldBe("KWD_WeapMaterialIron.svg");
        row.Icon.ShouldBe(new PreviewIcon("SKSE/Plugins/Wheeler/resources/icons_custom/KWD_WeapMaterialIron.svg"));
        preview.Show(modlist.Context(bare), Effective("Archived", "WeapTypeDagger")).ShouldHaveSingleItem().Value.ShouldBe("Wheeler's own icon for its type");
    }

    private static EffectiveRecord Effective(params string[] keywords) =>
        new(keywords.Select(k => (KeywordRef)new RuntimeKeyword(k)).ToHashSet(), null, new Dictionary<RecordField, double>());
}
