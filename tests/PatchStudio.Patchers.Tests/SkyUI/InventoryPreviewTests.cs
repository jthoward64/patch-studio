// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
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
    [InlineData(ArmorType.LightArmor, BipedObjectFlag.Body | BipedObjectFlag.Hands, null, "Light", "Body", "lightarmor_body", 0x756000)]
    [InlineData(ArmorType.Clothing, BipedObjectFlag.Ring, null, "Jewelry", "Ring", "armor_ring", 0xEDDA87)]
    [InlineData(ArmorType.Clothing, BipedObjectFlag.Amulet, "VendorItemClothing", "Clothing", "Amulet", "default_armor", 0xEDDA87)]
    [InlineData(ArmorType.Clothing, BipedObjectFlag.Hair | BipedObjectFlag.Circlet, null, "Clothing", "Head", "clothing_head", 0xEDDA87)]
    [InlineData(ArmorType.HeavyArmor, (BipedObjectFlag)0x8000, null, "Heavy", "", "default_armor", 0x6B7585)]
    public void ShowsWeightClassSlotMaterialAndIconAsSkyUIDecidesThem(
        ArmorType type, BipedObjectFlag slots, string? vendor, string weight, string slot, string icon, int color)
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

        rows.Select(r => (r.Label, r.Value)).ShouldBe([("Weight class", weight), ("Slot", slot), ("Material", "Glass"), ("Icon", icon)]);
        rows[2].Source.ShouldBe("ArmorMaterialGlass");
        rows[3].Icon.ShouldBe(new PreviewIcon("Interface/skyui/icons_item_psychosteve.swf", icon, color));
    }

    [Fact]
    public void ShowsTheSlotTheProjectGivesAnArmor()
    {
        var armor = _items.Armors.AddNew("Band");
        armor.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.Clothing, FirstPersonFlags = BipedObjectFlag.Ring };
        var (modlist, preview) = Open();
        var context = modlist.Context(armor);

        var rows = preview.Show(context, EffectiveRecord.Of(context, [new Edit(armor.FormKey, new AddBipedSlot(32)), new Edit(armor.FormKey, new RemoveBipedSlot(36))]));

        rows.Single(r => r.Label == "Slot").Value.ShouldBe("Body");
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

        preview.Show(modlist.Context(hammer), Effective(hammer.Keywords)).Select(r => r.Value).ShouldBe(["Warhammer", "Daedric", "weapon_hammer"]);
        preview.Show(modlist.Context(axe), Effective([])).Select(r => r.Value).ShouldBe(["Battleaxe", "Other", "weapon_battleaxe"]);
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
        BuiltPatchers.Get("skyui").Open(new TestModlist(GameRelease.SkyrimSE, _items), NullLogger.Instance).ShouldBeNull();

    private static EffectiveRecord Effective(IEnumerable<IFormLinkGetter<IKeywordGetter>> keywords) =>
        new(keywords.Select(k => (KeywordRef)new KeywordForm(k.FormKey)).ToHashSet(), null, new Dictionary<RecordField, double>());

    private (TestModlist Modlist, IRecordPreview Preview) Open()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyui, _items);
        return (modlist, BuiltPatchers.Open("skyui", modlist).Previews.ShouldHaveSingleItem());
    }
}
