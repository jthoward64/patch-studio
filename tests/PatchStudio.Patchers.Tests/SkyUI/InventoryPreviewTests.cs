// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyUI;

public sealed class InventoryPreviewTests
{
    private readonly SkyrimMod _skyui = new(ModKey.FromFileName("SkyUI_SE.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _items = new(ModKey.FromFileName("Items.esp"), SkyrimRelease.SkyrimSE);

    [Theory]
    [InlineData(ArmorType.LightArmor, BipedObjectFlag.Body | BipedObjectFlag.Hands, null, "Light", "Body")]
    [InlineData(ArmorType.Clothing, BipedObjectFlag.Ring, null, "Jewelry", "Ring")]
    [InlineData(ArmorType.Clothing, BipedObjectFlag.Amulet, "VendorItemClothing", "Clothing", "Amulet")]
    [InlineData(ArmorType.Clothing, BipedObjectFlag.Hair | BipedObjectFlag.Circlet, null, "Clothing", "Head")]
    [InlineData(ArmorType.HeavyArmor, (BipedObjectFlag)0x8000, null, "Heavy", "")]
    public void ShowsWeightClassSlotAndMaterialAsSkyUIDecidesThem(ArmorType type, BipedObjectFlag slots, string? vendor, string weight, string slot)
    {
        var armor = _items.Armors.AddNew("Thing");
        armor.BodyTemplate = new BodyTemplate { ArmorType = type, FirstPersonFlags = slots };
        if (vendor is not null)
        {
            armor.Keywords = [_items.Keywords.AddNew(vendor).ToLink()];
        }
        var (modlist, preview) = Open();
        var effective = new EffectiveRecord(
            new HashSet<KeywordRef>([.. armor.Keywords?.Select(k => (KeywordRef)new KeywordForm(k.FormKey)) ?? [], new RuntimeKeyword("ArmorMaterialGlass")]),
            null,
            new Dictionary<RecordField, double>());

        var rows = preview.Show(modlist.Context(armor), effective);

        rows.Select(r => (r.Label, r.Value)).ShouldBe([("Weight class", weight), ("Slot", slot), ("Material", "Glass")]);
        rows[2].Source.ShouldBe("ArmorMaterialGlass");
    }

    [Fact]
    public void ShowsTwoHandedAxesWithTheWarhammerKeywordAsWarhammers()
    {
        var hammer = _items.Weapons.AddNew("Hammer");
        hammer.Data = new WeaponData { AnimationType = WeaponAnimationType.TwoHandAxe };
        hammer.Keywords = [_items.Keywords.AddNew("WeapTypeWarhammer").ToLink(), _items.Keywords.AddNew("WeapMaterialDaedric").ToLink()];
        var axe = _items.Weapons.AddNew("Axe");
        axe.Data = new WeaponData { AnimationType = WeaponAnimationType.TwoHandAxe };
        var (modlist, preview) = Open();

        preview.Show(modlist.Context(hammer), Effective(hammer.Keywords)).Select(r => r.Value).ShouldBe(["Warhammer", "Daedric"]);
        preview.Show(modlist.Context(axe), Effective([])).Select(r => r.Value).ShouldBe(["Battleaxe", "Other"]);
    }

    [Fact]
    public void BaseFormIdsOverrideTheType()
    {
        var pickaxe = new Weapon(new FormKey(_items.ModKey, 0x0E3C16), SkyrimRelease.SkyrimSE) { Data = new WeaponData { AnimationType = WeaponAnimationType.TwoHandAxe } };
        _items.Weapons.Add(pickaxe);
        var (modlist, preview) = Open();

        preview.Show(modlist.Context(pickaxe), Effective([]))[0].Value.ShouldBe("Pickaxe");
    }

    [Fact]
    public void OpensOnlyWhenSkyUIIsLoaded() =>
        Patchers.Get("skyui").Open(new TestModlist(GameRelease.SkyrimSE, _items)).ShouldBeNull();

    private static EffectiveRecord Effective(IEnumerable<IFormLinkGetter<IKeywordGetter>> keywords) =>
        new(keywords.Select(k => (KeywordRef)new KeywordForm(k.FormKey)).ToHashSet(), null, new Dictionary<RecordField, double>());

    private (TestModlist Modlist, IRecordPreview Preview) Open()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyui, _items);
        return (modlist, Patchers.Open("skyui", modlist).Previews.ShouldHaveSingleItem());
    }
}
