// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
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
            [new TakenOutfit("LeatherOutfit", [hood.FormKey, armor.FormKey, boots.FormKey]), new TakenOutfit("LeatherOutfitNoHelmet", [armor.FormKey, boots.FormKey])]);
        session.Do(actions).Problems.ShouldBeEmpty();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        made.Distinct().Count().ShouldBe(2);
        session.Created.ShouldBe(made, ignoreOrder: true);
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var outfits = patch.Outfits.ToDictionary(o => o.EditorID!, o => o.Items!.Select(i => i.FormKey).ToList());
        outfits.Keys.ShouldBe(["LeatherOutfit", "LeatherOutfitNoHelmet"], ignoreOrder: true);
        outfits["LeatherOutfit"].ShouldBe([hood.FormKey, armor.FormKey, boots.FormKey], ignoreOrder: true);
        outfits["LeatherOutfitNoHelmet"].ShouldBe([armor.FormKey, boots.FormKey], ignoreOrder: true);
    }
}
