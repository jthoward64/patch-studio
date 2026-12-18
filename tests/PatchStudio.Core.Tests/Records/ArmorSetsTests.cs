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

    [Fact]
    public void ModelsNamedByCodesOfTheirOwnAreSetsOfTheirOwnWhileOnePaintAcrossModelsStaysOneSet()
    {
        using var tree = new TempTree();
        var works = new SkyrimMod(ModKey.FromFileName("Works.esp"), SkyrimRelease.SkyrimSE);
        var t51Arm = Piece(works, "PA_T51_LArm", "T-51 Left Arm", "armor/power/arm.nif", 33);
        var t51Leg = Piece(works, "PA_T51_LLeg", "T-51 Left Leg", "armor/power/leg.nif", 37);
        var x01Arm = Piece(works, "PA_X01_LArm", "X-01 Left Arm", "armor/power/arm.nif", 33);
        var x01Leg = Piece(works, "PA_X01_LLeg", "X-01 Left Leg", "armor/power/leg.nif", 37);
        var paint = new SkyrimMod(ModKey.FromFileName("TribalPaint.esl"), SkyrimRelease.SkyrimSE);
        var tribalT51 = Piece(paint, "PA_Tribal_T51", "Tribal T-51 Helmet", "armor/power/tribal.nif", 31);
        var tribalX01 = Piece(paint, "PA_Tribal_X01", "Tribal X-01 Helmet", "armor/power/tribal.nif", 31);
        var suit = Piece(works, "VaultSuit2", "Vault Suit V2", "armor/vault/suit.nif", 32);
        var suitBoots = Piece(works, "VaultSuitBoots", "Vault Suit Boots V3", "armor/vault/boots.nif", 37);
        var records = SetArmors.Load(tree, works, paint);
        var catalog = records.Catalog(records.Kind("Armor"));

        var found = ArmorSets.Of(records, _ => null, [.. new[] { t51Arm, x01Arm, tribalT51, suit }.Select(a => catalog.Find(a.FormKey)!)]).ToDictionary(s => s.Armor);

        found[t51Arm.FormKey].Pieces.ShouldBe([t51Arm.FormKey, t51Leg.FormKey], ignoreOrder: true);
        found[x01Arm.FormKey].Pieces.ShouldBe([x01Arm.FormKey, x01Leg.FormKey], ignoreOrder: true);
        found[tribalT51.FormKey].Pieces.ShouldBe([tribalT51.FormKey, tribalX01.FormKey], ignoreOrder: true);
        found[suit.FormKey].Pieces.ShouldBe([suit.FormKey, suitBoots.FormKey], ignoreOrder: true);
    }
}
