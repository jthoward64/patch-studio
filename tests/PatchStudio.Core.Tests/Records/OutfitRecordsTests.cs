// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Sets;
using Shouldly;
using static PatchStudio.Core.Tests.Records.SetArmors;

namespace PatchStudio.Core.Tests.Records;

public sealed class OutfitRecordsTests
{
    [Fact]
    public void AnOutfitIsNamedForTheWordsItsPiecesShareButPieceWordsThenOutfitAndItsVariantBehindThePrefix()
    {
        OutfitNames.Of("", ["ArmorElvenCuirass", "ArmorElvenBoots", "ArmorElvenHelmet"], null).ShouldBe("ElvenOutfit");
        OutfitNames.Of("PS_", ["ArmorElvenCuirass", "ArmorElvenBoots"], LighterOutfit.WithoutHead).ShouldBe("PS_ElvenOutfitNoHelmet");
        OutfitNames.Of("", ["LeatherArmorBlack", "LeatherHoodBlack", "LeatherBoots"], LighterOutfit.WithoutHeadAndArms).ShouldBe("LeatherOutfitNoHelmetGloves");
        OutfitNames.Of("", ["dark_brotherhood_robes", "dark_brotherhood_hood"], null).ShouldBe("DarkBrotherhoodOutfit");
        OutfitNames.Of("", ["Cuirass", null], null).ShouldBe("Outfit");
    }

    [Fact]
    public void OutfitsTakenInOneStepAreRecordsOfTheProjectsOwnEachWithItsOwnIdHoldingItsPiecesInTheExportedPlugin()
    {
        using var tree = new TempTree();
        var wardrobe = new SkyrimMod(ModKey.FromFileName("Wardrobe.esp"), SkyrimRelease.SkyrimSE);
        var hood = Piece(wardrobe, "LeatherHood", "Leather Hood", "armor/leather/hood.nif", 31);
        var armor = Piece(wardrobe, "LeatherArmor", "Leather Armor", "armor/leather/armor.nif", 32);
        var boots = Piece(wardrobe, "LeatherBoots", "Leather Boots", "armor/leather/boots.nif", 37);
        var session = new ProjectSession(Data(tree, wardrobe), Project.Of([]), tree.Path("project"), []);

        var (made, actions) = OutfitRecords.Plan(session.Project, session.Modlist.Release,
            [Outfit("LeatherOutfit", hood, armor, boots), Outfit("LeatherOutfitNoHelmet", armor, boots)], null, _ => null);
        session.Do(actions).Problems.ShouldBeEmpty();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        made.Distinct().Count().ShouldBe(2);
        session.Created.ShouldBe(made, ignoreOrder: true);
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var outfits = patch.Outfits.ToDictionary(o => o.EditorID!, o => o.Items!.Select(i => i.FormKey).ToList());
        outfits.Keys.ShouldBe(["LeatherOutfit", "LeatherOutfitNoHelmet"], ignoreOrder: true);
        outfits["LeatherOutfit"].ShouldBe([hood.FormKey, armor.FormKey, boots.FormKey], ignoreOrder: true);
        outfits["LeatherOutfitNoHelmet"].ShouldBe([armor.FormKey, boots.FormKey], ignoreOrder: true);
        patch.LeveledItems.ShouldBeEmpty();
    }

    [Fact]
    public void ARoleOfSeveralAlternativesOrAChanceOfNoneIsAListPickingOneAndPiecesWornTogetherAListGivingThemAll()
    {
        using var tree = new TempTree();
        var wardrobe = new SkyrimMod(ModKey.FromFileName("Wardrobe.esp"), SkyrimRelease.SkyrimSE);
        var black = Piece(wardrobe, "LeatherHoodBlack", "Black Leather Hood", "armor/leather/hood.nif", 31);
        var red = Piece(wardrobe, "LeatherHoodRed", "Red Leather Hood", "armor/leather/hood.nif", 31);
        var armor = Piece(wardrobe, "LeatherArmor", "Leather Armor", "armor/leather/armor.nif", 32);
        var bra = Piece(wardrobe, "SilkBra", "Silk Bra", "clothes/silk/bra.nif", 32);
        var skirt = Piece(wardrobe, "SilkSkirt", "Silk Skirt", "clothes/silk/skirt.nif", 49);
        var boots = Piece(wardrobe, "LeatherBoots", "Leather Boots", "armor/leather/boots.nif", 37);
        var plate = Piece(wardrobe, "SteelPlateArmor", "Steel Plate Armor", "armor/steelplate/armor.nif", 32);
        var session = new ProjectSession(Data(tree, wardrobe), Project.Of([]), tree.Path("project"), []);
        var names = new[] { black, red, armor, bra, skirt, boots, plate }.ToDictionary(a => a.FormKey, a => a.EditorID);
        var leather = new TakenOutfit("LeatherOutfit",
            [new TakenRole([[black.FormKey], [red.FormKey]], 50), new TakenRole([[armor.FormKey], [bra.FormKey, skirt.FormKey]]), TakenRole.Of(boots.FormKey)], 3);
        var steel = new TakenOutfit("SteelOutfit", [TakenRole.Of(plate.FormKey), TakenRole.Of(boots.FormKey)], 20);

        OutfitRecords.Names([leather], null, names.GetValueOrDefault).ShouldBe(["LeatherOutfitHood", "LeatherOutfit2", "LeatherOutfit2Silk", "LeatherOutfit"], ignoreOrder: true);
        var joined = OutfitRecords.Names([leather, steel], "MercenaryOutfit", names.GetValueOrDefault);
        var (made, actions) = OutfitRecords.Plan(session.Project, session.Modlist.Release, [leather, steel], "MercenaryOutfit", names.GetValueOrDefault);
        session.Do(actions).Problems.ShouldBeEmpty();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var lists = patch.LeveledItems.ToDictionary(l => l.EditorID!);
        var ids = patch.LeveledItems.ToDictionary(l => l.FormKey, l => l.EditorID!);
        (string, short)[] Entries(string list) => [.. lists[list].Entries!.Select(e => (ids.GetValueOrDefault(e.Data!.Reference.FormKey) ?? names[e.Data.Reference.FormKey]!, e.Data.Level))];
        lists.Keys.Append(patch.Outfits.Single().EditorID!).ShouldBe(joined, ignoreOrder: true);
        made.ShouldHaveSingleItem();
        patch.Outfits.Single().Items!.Select(i => ids[i.FormKey]).ShouldBe(["MercenaryOutfitList"]);
        Entries("MercenaryOutfitList").ShouldBe([("LeatherOutfit", (short)3), ("SteelOutfit", (short)20)], ignoreOrder: true);
        lists["MercenaryOutfitList"].Flags.ShouldBe((LeveledItem.Flag)0);
        lists["LeatherOutfit"].Flags.HasFlag(LeveledItem.Flag.UseAll).ShouldBeTrue();
        Entries("LeatherOutfit").Select(e => e.Item1).ShouldBe(["LeatherOutfitHood", "LeatherOutfit2", "LeatherBoots"], ignoreOrder: true);
        (lists["LeatherOutfitHood"].ChanceNone, lists["LeatherOutfitHood"].Flags.HasFlag(LeveledItem.Flag.UseAll)).ShouldBe((new Percent(0.5), false));
        Entries("LeatherOutfitHood").Select(e => e.Item1).ShouldBe(["LeatherHoodBlack", "LeatherHoodRed"], ignoreOrder: true);
        Entries("LeatherOutfit2").Select(e => e.Item1).ShouldBe(["LeatherArmor", "LeatherOutfit2Silk"], ignoreOrder: true);
        lists["LeatherOutfit2Silk"].Flags.HasFlag(LeveledItem.Flag.UseAll).ShouldBeTrue();
        Entries("LeatherOutfit2Silk").Select(e => e.Item1).ShouldBe(["SilkBra", "SilkSkirt"], ignoreOrder: true);
        Entries("SteelOutfit").Select(e => e.Item1).ShouldBe(["SteelPlateArmor", "LeatherBoots"], ignoreOrder: true);
    }

    private static TakenOutfit Outfit(string editorId, params Armor[] pieces) => new(editorId, [.. pieces.Select(p => TakenRole.Of(p.FormKey))]);
}
