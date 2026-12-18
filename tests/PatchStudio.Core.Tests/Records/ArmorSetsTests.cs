// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class ArmorSetsTests
{
    [Fact]
    public void ArmorsOfOneDesignInAModAreASetWithTheirCopiesAndTheBodyPartsTheyLeaveBare()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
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
        tree.Dir($"{mods}/Sets");
        sets.WriteToBinary(tree.Path($"{mods}/Sets/Sets.esp"));
        var other = new SkyrimMod(ModKey.FromFileName("Other.esp"), SkyrimRelease.SkyrimSE);
        var theirs = Piece(other, "ArmorElvenGauntlets", "Elven Gauntlets", "armor/sets/elvengauntlets.nif", 33);
        tree.Dir($"{mods}/Other");
        other.WriteToBinary(tree.Path($"{mods}/Other/Other.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Sets.esp\n*Other.esp\n");
        var records = new RecordResolver(GameData.Load(TestAmethyst.Profile(tree, "+Other\n+Sets\n")), RecordKinds.For(GameRelease.SkyrimSE));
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
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var big = new SkyrimMod(ModKey.FromFileName("Big.esp"), SkyrimRelease.SkyrimSE);
        List<Armor> rings = [.. Enumerable.Range(0, 70).Select(i => Piece(big, $"Ring{i:00}", "Moonstone Ring", $"jewelry/ring{i:00}/ring.nif", 36))];
        var robe = Piece(big, "MageRobe", "Mage Robes", "clothes/mage/robe.nif", 32);
        var hood = Piece(big, "MageHood", "Mage Hood", "clothes/mage/hood.nif", 31);
        tree.Dir($"{mods}/Big");
        big.WriteToBinary(tree.Path($"{mods}/Big/Big.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Big.esp\n");
        var records = new RecordResolver(GameData.Load(TestAmethyst.Profile(tree, "+Big\n")), RecordKinds.For(GameRelease.SkyrimSE));
        var catalog = records.Catalog(records.Kind("Armor"));

        var found = ArmorSets.Of(records, _ => null, [catalog.Find(rings[0].FormKey)!, catalog.Find(robe.FormKey)!]).ToDictionary(s => s.Armor);

        found[rings[0].FormKey].Pieces.ShouldBe([rings[0].FormKey]);
        found[robe.FormKey].Pieces.ShouldBe([robe.FormKey, hood.FormKey], ignoreOrder: true);
    }

    [Fact]
    public void TiersOfOneDesignNamedForTheirMaterialsAreSetsOfTheirOwnWhileAVariantNamedForItsTiersMaterialStays()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var forge = new SkyrimMod(ModKey.FromFileName("Forge.esp"), SkyrimRelease.SkyrimSE);
        var iron = forge.Keywords.AddNew("ArmorMaterialIron");
        var banded = forge.Keywords.AddNew("ArmorMaterialIronBanded");
        var ebony = forge.Keywords.AddNew("ArmorMaterialEbony");
        var ironHelmet = Made(Piece(forge, "IronHelmet", "Iron Helmet", "armor/forge/helmet.nif", 31), iron);
        var ebonyHelmet = Made(Piece(forge, "EbonyHelmet", "Ebony Helmet", "armor/forge/helmet.nif", 31), ebony);
        var ironArmor = Made(Piece(forge, "IronCuirass", "Iron Armor", "armor/forge/iron.nif", 32), iron);
        var bandedArmor = Made(Piece(forge, "IronBandedCuirass", "Banded Iron Armor", "armor/forge/iron.nif", 32), banded);
        tree.Dir($"{mods}/Forge");
        forge.WriteToBinary(tree.Path($"{mods}/Forge/Forge.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Forge.esp\n");
        var records = new RecordResolver(GameData.Load(TestAmethyst.Profile(tree, "+Forge\n")), RecordKinds.For(GameRelease.SkyrimSE));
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

    private static Armor Piece(SkyrimMod mod, string editorId, string name, string model, params int[] slots)
    {
        var flags = (BipedObjectFlag)slots.Aggregate(0u, (all, slot) => all | (1u << (slot - 30)));
        var addon = mod.ArmorAddons.AddNew(editorId + "AA");
        addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = flags };
        addon.WorldModel = new Mutagen.Bethesda.Plugins.Records.GenderedItem<Model?>(new Model { File = model }, new Model { File = model });
        var armor = mod.Armors.AddNew(editorId);
        armor.Name = name;
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = flags };
        armor.Armature.Add(addon.ToLink());
        return armor;
    }
}
