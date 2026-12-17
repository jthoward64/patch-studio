// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Shouldly;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class OutfitMeshShapeGroupsTests
{
    [Theory]
    [InlineData("AND_ArmorTop", "AND_Bra")]
    [InlineData("AND_ArmorTopT_Low", "AND_Bra_NoCover")]
    [InlineData("AND_ArmorTop_Male", "AND_Bra_Male")]
    [InlineData("AND_ArmorBottom", "AND_Thong")]
    [InlineData("AND_Hotpants", "AND_Underwear")]
    [InlineData("AND_ArmorBottom", "AND_CString")]
    [InlineData("AND_Thong", "AND_Thong_NoCover")]
    [InlineData("AND_ArmorBottom_Male", "AND_BananaHammock")]
    [InlineData("SLA_PantsNormal", "SLA_ThongT")]
    [InlineData("SLA_MicroHotpants", "SLA_PantiesNormal")]
    public void MeshShapeSuggestsOneOfATopAndABraAndOneOfABottomAndWhatIsWornBeneathIt(string one, string other)
    {
        var recipe = MeshShape();

        ((string?)recipe.Group(one)).ShouldNotBeNull();
        ((string?)recipe.Group(one)).ShouldBe((string?)recipe.Group(other));
    }

    [Theory]
    [InlineData("AND_ArmorTop", "AND_ArmorBottom")]
    [InlineData("AND_ArmorTop", "AND_ArmorTop_Male")]
    [InlineData("AND_ArmorTop_NoCover", "AND_Bra")]
    [InlineData("AND_Miniskirt", "AND_Thong")]
    [InlineData("SLA_MiniSkirt", "SLA_PantiesNormal")]
    [InlineData("SLA_Brabikini", "SLA_PantiesNormal")]
    [InlineData("SLA_ArmorPartTop", "SLA_Brabikini")]
    [InlineData("SLA_ArmorPartBottom", "SLA_ThongT")]
    public void WhatOnePieceIsOftenBothIsSuggestedApart(string one, string other)
    {
        var recipe = MeshShape();
        var group = (string?)recipe.Group(one);

        (group is null || group != (string?)recipe.Group(other)).ShouldBeTrue();
    }

    // the outfit patcher's mesh shape Recipe with every catalogued keyword offered; the patcher's own copy of the kit, so dynamic
    private static dynamic MeshShape()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE)) { MeshShape = new FakeMeshShape(), OffersMissing = true };
        return BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "mesh-shape");
    }
}
