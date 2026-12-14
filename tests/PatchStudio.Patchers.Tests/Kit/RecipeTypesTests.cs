// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class RecipeTypesTests
{
    [Fact]
    public void OutfitAndSakrCoverageAreOneTypeWordedAlikeForArmor()
    {
        var andd = new SkyrimMod(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);
        andd.Keywords.AddNew("AND_Bra");
        var sakr = new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("SkimpyArmorKeywordResource.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        sakr.Keywords.AddNew("sakr_kwd_topFull");

        var outfit = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE, andd) { Coverage = new FakeCoverage() }).Recipes.Single(r => r.Info.Name == "coverage");
        var skimpy = BuiltPatchers.Open("sakr", new TestModlist(GameRelease.Fallout4, sakr) { Coverage = new FakeCoverage() }).Recipes.ShouldHaveSingleItem();

        outfit.Type.ShouldBe(new RecipeType(RecipeType.Coverage, "Coverage", "Keywords for what an armor's meshes cover, measured on the body"));
        skimpy.Type.ShouldBe(outfit.Type);
        outfit.RecordTypes.ShouldBe(["Armor"]);
        skimpy.RecordTypes.ShouldBe(["Armor"]);
    }
}
