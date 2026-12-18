// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records.Sets;
using Shouldly;
using static PatchStudio.Core.Tests.Records.SetArmors;

namespace PatchStudio.Core.Tests.Records;

public sealed class OutfitProposalsTests
{
    [Fact]
    public void TheBestOutfitHoldsTheSetsPiecesOfTheSeedsColourWithoutItsShieldAndAnotherFillsTheHandsFromTheModsOtherPiecesBelowIt()
    {
        using var tree = new TempTree();
        var wardrobe = new SkyrimMod(ModKey.FromFileName("Wardrobe.esp"), SkyrimRelease.SkyrimSE);
        var blackHood = Piece(wardrobe, "LeatherHoodBlack", "Black Leather Hood", "armor/leather/hood.nif", 31);
        var redHood = Piece(wardrobe, "LeatherHoodRed", "Red Leather Hood", "armor/leather/hood.nif", 31);
        var blackArmor = Piece(wardrobe, "LeatherArmorBlack", "Black Leather Armor", "armor/leather/armor.nif", 32);
        var redArmor = Piece(wardrobe, "LeatherArmorRed", "Red Leather Armor", "armor/leather/armor.nif", 32);
        var boots = Piece(wardrobe, "LeatherBoots", "Leather Boots", "armor/leather/boots.nif", 37);
        var shield = Piece(wardrobe, "LeatherShield", "Leather Shield", "armor/leather/shield.nif", 39);
        var gloves = Piece(wardrobe, "SilkGloves", "Silk Gloves", "clothes/silk/gloves.nif", 33);
        var records = Load(tree, wardrobe);
        var catalog = records.Catalog(records.Kind("Armor"));

        var proposals = OutfitProposals.Of(records, _ => null, [catalog.Find(blackArmor.FormKey)!])[blackArmor.FormKey];

        var best = proposals[0];
        best.Pieces.ShouldBe([blackHood.FormKey, blackArmor.FormKey, boots.FormKey], ignoreOrder: true);
        best.Mixed.ShouldBeFalse();
        best.Roles[0].Alternatives[best.Roles[0].Chosen!.Value].ShouldBe([blackArmor.FormKey]);
        best.Roles.SelectMany(r => r.Alternatives).SelectMany(a => a).ShouldNotContain(shield.FormKey);
        best.Roles.Single(r => r.Alternatives.Any(a => a.Contains(redHood.FormKey))).Alternatives[0].ShouldBe([blackHood.FormKey]);
        best.Lighter.ShouldHaveSingleItem().Kind.ShouldBe(LighterOutfit.WithoutHead);
        best.Lighter[0].Pieces.ShouldBe([blackArmor.FormKey, boots.FormKey], ignoreOrder: true);
        best.LighterOf(new HashSet<FormKey> { redHood.FormKey, blackArmor.FormKey, boots.FormKey }).ShouldHaveSingleItem().Pieces.ShouldBe([blackArmor.FormKey, boots.FormKey], ignoreOrder: true);
        var filled = proposals.First(p => p.Mixed);
        filled.Pieces.ShouldBe([blackHood.FormKey, blackArmor.FormKey, boots.FormKey, gloves.FormKey], ignoreOrder: true);
        filled.Roles.Single(r => r.Filled).Alternatives.ShouldBe([[gloves.FormKey]]);
        proposals.SelectMany(p => p.Pieces).ShouldNotContain(redArmor.FormKey);
    }
}
