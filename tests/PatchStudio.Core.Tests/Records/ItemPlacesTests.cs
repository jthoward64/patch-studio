// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records.Placement;
using Shouldly;
using static PatchStudio.Core.Tests.Records.SetArmors;

namespace PatchStudio.Core.Tests.Records;

public sealed class ItemPlacesTests
{
    [Fact]
    public void AnItemIsSuggestedTheListsAndVendorsHoldingTheItemsMostLikeItAtTheirLevelButNotTestChestsOrListsAlreadyHoldingIt()
    {
        using var tree = new TempTree();
        var armory = new SkyrimMod(ModKey.FromFileName("Armory.esp"), SkyrimRelease.SkyrimSE);
        var sword = armory.Keywords.AddNew("WeapTypeSword");
        var bow = armory.Keywords.AddNew("WeapTypeBow");
        Weapon Make(string editorId, string name, Keyword type, uint value)
        {
            var weapon = armory.Weapons.AddNew(editorId);
            weapon.Name = name;
            weapon.Keywords = [type.ToLink()];
            weapon.BasicStats = new WeaponBasicStats { Value = value, Weight = 10 };
            return weapon;
        }
        var iron = Make("IronSword", "Iron Sword", sword, 25);
        var ironLong = Make("IronLongsword", "Iron Longsword", sword, 30);
        var steel = Make("SteelSword", "Steel Sword", sword, 45);
        var huntingBow = Make("HuntingBow", "Hunting Bow", bow, 50);
        var longbow = Make("Longbow", "Longbow", bow, 30);
        var newSword = Make("NewIronBroadsword", "Iron Broadsword", sword, 28);
        var shortsword = Make("IronShortsword", "Iron Shortsword", sword, 20);
        LeveledItem List(string editorId, params (Weapon Item, int Level)[] entries)
        {
            var list = armory.LeveledItems.AddNew(editorId);
            list.Entries = [.. entries.Select(e => new LeveledItemEntry { Data = new LeveledItemEntryData { Reference = e.Item.ToLink<IItemGetter>(), Level = (short)e.Level, Count = 1 } })];
            return list;
        }
        var swords = List("LItemWeaponSwordIron", (iron, 4), (ironLong, 6));
        var already = List("LItemNewSwords", (newSword, 8));
        var bows = List("LItemWeaponBows", (huntingBow, 1), (longbow, 1));
        var vendor = List("LItemVendorWeaponsBlacksmith", (iron, 1), (steel, 1), (huntingBow, 1));
        var chest = armory.Containers.AddNew("QATestChestWeapons");
        chest.Items = [.. new[] { iron, ironLong, steel, huntingBow, longbow }.Select(w => new ContainerEntry { Item = new ContainerItem { Item = w.ToLink<IItemGetter>(), Count = 1 } })];
        var records = Load(tree, armory);
        var weapons = records.Kind("Weapon");

        var placing = new ItemPlaces(records);
        var places = placing.Of(weapons, [records.Catalog(weapons).Find(newSword.FormKey)!])[newSword.FormKey];
        var bothBows = placing.Of(weapons, [.. new[] { huntingBow, longbow }.Select(b => records.Catalog(weapons).Find(b.FormKey)!)]);

        places[0].ShouldBe(new SuggestedPlace(swords.FormKey, PlaceKind.List, 5, places[0].Like));
        places[0].Like.ShouldBe([ironLong.FormKey, iron.FormKey], ignoreOrder: true);
        places.Single(p => p.Holder == vendor.FormKey).Kind.ShouldBe(PlaceKind.Vendor);
        places.Select(p => p.Holder).ShouldNotContain(chest.FormKey);
        places.Select(p => p.Holder).ShouldNotContain(already.FormKey);
        places.Select(p => p.Holder).ToList().IndexOf(vendor.FormKey).ShouldBeLessThan(places.Count - 1);
        var shared = ItemPlaces.Shared(bothBows.Values, 3);
        shared.Select(p => p.Holder).ShouldNotContain(bows.FormKey);
        shared.Select(p => p.Holder).ShouldContain(vendor.FormKey);
        ItemPlaces.Shared([places, [.. places.Skip(1)]], 1).ShouldHaveSingleItem().Holder.ShouldBe(places[1].Holder);
        placing.Level(weapons, [records.Catalog(weapons).Find(ironLong.FormKey)!]).ShouldBe((short)6);
        placing.Level(weapons, [records.Catalog(weapons).Find(shortsword.FormKey)!]).ShouldBe((short)5);
    }
}
