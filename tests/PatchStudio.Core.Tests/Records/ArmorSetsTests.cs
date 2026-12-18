// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using Shouldly;
using static PatchStudio.Core.Tests.Records.SetArmors;

namespace PatchStudio.Core.Tests.Records;

public sealed class ArmorSetsTests
{
    [Fact]
    public void ArmorsOfOneDesignInAModAreASetWithTheirCopiesAndTheBodyPartsTheyLeaveBare()
    {
        using var tree = new TempTree();
        var sets = new SkyrimMod(ModKey.FromFileName("Sets.esp"), SkyrimRelease.SkyrimSE);
        var cuirass = Piece(sets, "ArmorElvenCuirass", "Elven Armor", "armor/sets/elvencuirass.nif", 32);
        var boots = Piece(sets, "ArmorElvenBoots", "Elven Boots", "armor/sets/elvenboots.nif", 37);
        var helmet = Piece(sets, "ArmorElvenHelmet", "Elven Helmet", "armor/sets/elvenhelmet.nif", 30, 31);
        var speed = sets.Armors.AddNew("EnchArmorElvenBootsSpeed");
        speed.Name = "Elven Boots of Speed";
        speed.TemplateArmor.SetTo(boots);
        var glass = Piece(sets, "ArmorGlassCuirass", "Glass Armor", "armor/sets/glasscuirass.nif", 32);
        var gauntlets = Piece(sets, "ArmorGlassGauntlets", "Glass Gauntlets", "armor/sets/glassgauntlets.nif", 33);
        var skin = Piece(sets, "ArmorElvenSkin", "Elven Skin", "armor/sets/elvenskin.nif", 32);
        skin.MajorFlags |= Armor.MajorFlag.NonPlayable;
        var other = new SkyrimMod(ModKey.FromFileName("Other.esp"), SkyrimRelease.SkyrimSE);
        var theirs = Piece(other, "ArmorElvenGauntlets", "Elven Gauntlets", "armor/sets/elvengauntlets.nif", 33);
        var records = SetArmors.Load(tree, sets, other);
        var catalog = records.Catalog(records.Kind("Armor"));
        static string? ModOf(string plugin) => plugin switch { "Sets.esp" => "Sets", "Other.esp" => "Other", _ => null };

        var found = ArmorSets.Of(records, ModOf, [.. new[] { boots, speed, glass, skin, theirs }.Select(a => catalog.Find(a.FormKey)!)]).ToDictionary(s => s.Armor);

        found[boots.FormKey].Pieces.ShouldBe([cuirass.FormKey, boots.FormKey, helmet.FormKey, speed.FormKey], ignoreOrder: true);
        found[boots.FormKey].Missing.ShouldBe([SlotGroupKind.Arms]);
        found[speed.FormKey].Pieces.ShouldBe(found[boots.FormKey].Pieces, ignoreOrder: true);
        found[glass.FormKey].Pieces.ShouldBe([glass.FormKey, gauntlets.FormKey], ignoreOrder: true);
        found[glass.FormKey].Missing.ShouldBe([SlotGroupKind.Head, SlotGroupKind.Legs]);
        found[skin.FormKey].Pieces.ShouldBe([skin.FormKey]);
        found[theirs.FormKey].Pieces.ShouldBe([theirs.FormKey]);
    }

    [Fact]
    public void AStemSharedByManyOfALargeModsArmorsDoesNotJoinThemWhileARareOneDoes()
    {
        using var tree = new TempTree();
        var big = new SkyrimMod(ModKey.FromFileName("Big.esp"), SkyrimRelease.SkyrimSE);
        List<Armor> rings = [.. Enumerable.Range(0, 70).Select(i => Piece(big, $"Ring{i:00}", "Moonstone Ring", $"jewelry/ring{i:00}/ring.nif", 36))];
        var robe = Piece(big, "MageRobe", "Mage Robes", "clothes/mage/robe.nif", 32);
        var hood = Piece(big, "MageHood", "Mage Hood", "clothes/mage/hood.nif", 31);
        var records = SetArmors.Load(tree, big);
        var catalog = records.Catalog(records.Kind("Armor"));

        var found = ArmorSets.Of(records, _ => null, [catalog.Find(rings[0].FormKey)!, catalog.Find(robe.FormKey)!]).ToDictionary(s => s.Armor);

        found[rings[0].FormKey].Pieces.ShouldBe([rings[0].FormKey]);
        found[robe.FormKey].Pieces.ShouldBe([robe.FormKey, hood.FormKey], ignoreOrder: true);
    }

    [Fact]
    public void TiersOfOneDesignNamedForTheirMaterialsAreSetsOfTheirOwnWhileAVariantNamedForItsTiersMaterialStays()
    {
        using var tree = new TempTree();
        var forge = new SkyrimMod(ModKey.FromFileName("Forge.esp"), SkyrimRelease.SkyrimSE);
        var iron = forge.Keywords.AddNew("ArmorMaterialIron");
        var banded = forge.Keywords.AddNew("ArmorMaterialIronBanded");
        var ebony = forge.Keywords.AddNew("ArmorMaterialEbony");
        var ironHelmet = Made(Piece(forge, "IronHelmet", "Iron Helmet", "armor/forge/helmet.nif", 31), iron);
        var ebonyHelmet = Made(Piece(forge, "EbonyHelmet", "Ebony Helmet", "armor/forge/helmet.nif", 31), ebony);
        var ironArmor = Made(Piece(forge, "IronCuirass", "Iron Armor", "armor/forge/iron.nif", 32), iron);
        var bandedArmor = Made(Piece(forge, "IronBandedCuirass", "Banded Iron Armor", "armor/forge/iron.nif", 32), banded);
        var records = SetArmors.Load(tree, forge);
        var catalog = records.Catalog(records.Kind("Armor"));

        var found = ArmorSets.Of(records, _ => null, [catalog.Find(ebonyHelmet.FormKey)!, catalog.Find(bandedArmor.FormKey)!]).ToDictionary(s => s.Armor);

        found[ebonyHelmet.FormKey].Pieces.ShouldBe([ebonyHelmet.FormKey]);
        found[bandedArmor.FormKey].Pieces.ShouldBe([ironHelmet.FormKey, ironArmor.FormKey, bandedArmor.FormKey], ignoreOrder: true);

        static Armor Made(Armor armor, Keyword material)
        {
            armor.Keywords = [material.ToLink()];
            return armor;
        }
    }
}
