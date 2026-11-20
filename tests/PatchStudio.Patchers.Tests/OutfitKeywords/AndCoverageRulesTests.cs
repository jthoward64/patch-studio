// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class AndCoverageRulesTests
{
    private readonly SkyrimMod _andd = new(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);

    public AndCoverageRulesTests()
    {
        foreach (var (id, editorId) in new[] { (0x824u, "AND_Microskirt"), (0x80Au, "AND_CString"), (0x805u, "AND_Underwear"), (0x822u, "AND_PelvicCurtain"), (0x80Cu, "AND_AssCurtain"), (0x821u, "AND_Miniskirt"), (0x806u, "AND_ChestCurtain"), (0x83Bu, "AND_ArmorTop_NoCover"), (0x817u, "AND_ShowgirlSkirt") })
        {
            _andd.Keywords.Add(new Keyword(new FormKey(_andd.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
    }

    [Fact]
    public void AMicroskirtCoversTheHipsAndThePelvisFrontAndLeavesTheButtocksBottomBare() =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [PelvisFront] = 1 }).ShouldContain("outfit:AND_Microskirt");

    [Fact]
    public void ASkirtOverTheButtocksBottomIsNoMicroskirt() =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [PelvisFront] = 1, [ButtLowerHalf] = 1 }).ShouldNotContain("outfit:AND_Microskirt");

    [Fact]
    public void ASkirtThatStartsBelowThePelvisFrontIsNoMicroskirt() =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [Leg.Left.InnerThigh] = 0 }).ShouldNotContain("outfit:AND_Microskirt");

    [Fact]
    public void ACStringCoversTheGenitalsWithNothingBehindOrRoundTheWaist() =>
        Suggested(new() { [Vulva] = 1 }).ShouldContain("outfit:AND_CString");

    [Fact]
    public void AStringWithSideStringsIsNoCString() =>
        Suggested(new() { [Vulva] = 1, [WaistRing] = 0.1 }).ShouldNotContain("outfit:AND_CString");

    [Fact]
    public void UnderwearLeavesTheTopOfTheThighsBare() =>
        Suggested(new() { [Vulva] = 1, [Buttocks] = 1, [Body] = 0.2 }).ShouldContain("outfit:AND_Underwear");

    [Fact]
    public void ASkirtHangingOverTheTopOfTheThighsIsNoUnderwear() =>
        Suggested(new() { [Vulva] = 1, [Buttocks] = 1, [Body] = 0.2, [Leg.Left.AroundThigh(0.1f)] = 1, [Leg.Right.AroundThigh(0.1f)] = 1 }).ShouldNotContain("outfit:AND_Underwear");

    [Fact]
    public void ARigidFlapOpenAtTheSidesIsAPelvicCurtainOverUnderwearBetweenTheThighs() =>
        Suggested(new() { [PelvisFrontOuter] = 1, [Vulva] = 1, [BetweenThighs] = 1 }).ShouldContain("outfit:AND_PelvicCurtain");

    [Fact]
    public void PanelsOpenAtTheSidesBehindAreAnAssCurtain() =>
        Suggested(new() { [ButtLowerHalfOuter] = 1, [RightOuterThigh] = 1 }).ShouldContain("outfit:AND_AssCurtain");

    [Fact]
    public void ASkirtClosedRoundTheThighsWithSkinShowingUnderItIsAMiniskirtNotAPelvicCurtain()
    {
        var suggested = Suggested(new() { [PelvisFrontOuter] = 1, [ButtLowerHalfOuter] = 1, [LeftOuterThigh] = 1, [RightOuterThigh] = 1 });

        suggested.ShouldContain("outfit:AND_Miniskirt");
        suggested.ShouldNotContain("outfit:AND_PelvicCurtain");
    }

    [Fact]
    public void ALongSkirtHidingTheSkinUnderItIsNoCurtain()
    {
        var under = FlashRing(new(PatchStudio.Contract.Coverage.BodyRegion.Pelvis, 0), new(0, -90), 20);
        var suggested = Suggested(new() { [PelvisFrontOuter] = 1, [ButtLowerHalfOuter] = 1, [LeftOuterThigh] = 1, [RightOuterThigh] = 1, [under] = 1 });

        suggested.ShouldNotContain("outfit:AND_Miniskirt");
        suggested.ShouldNotContain("outfit:AND_PelvicCurtain");
    }

    [Fact]
    public void StripsOverTheBreastsHangingFreeBelowThemAreAChestCurtain() =>
        Suggested(new() { [BreastFronts] = 0.4, [BreastUndersides] = 0.6, Gaps = { [BreastUndersides] = 2 } }).ShouldContain("outfit:AND_ChestCurtain");

    [Fact]
    public void ACupClosingUnderAndRoundTheBreastIsNoChestCurtain() =>
        Suggested(new() { [BreastFronts] = 1, [BreastUndersides] = 1, [BreastOuterSides] = 1 }).ShouldNotContain("outfit:AND_ChestCurtain");

    [Theory]
    [InlineData(0.5f, true)]
    [InlineData(7f, false)]
    public void ATopCoveringNothingLiesOnTheBackWhereACapeHangsOffIt(float gap, bool top) =>
        Suggested(new() { [ChestBack] = 1, Gaps = { [ChestBack] = gap } }).Contains("outfit:AND_ArmorTop_NoCover").ShouldBe(top);

    [Theory]
    [InlineData(0.5f, true)]
    [InlineData(7f, false)]
    public void AShowgirlSkirtHangsFromTheWaistWhereACapeHangsFromTheShoulders(float gap, bool skirt) =>
        Suggested(new() { [Rear] = 1, [ChestBack] = 1, Gaps = { [ChestBack] = gap } }).Contains("outfit:AND_ShowgirlSkirt").ShouldBe(skirt);

    private List<string> Suggested(FakeCoverage coverage)
    {
        var skirt = _andd.Armors.AddNew("Skirt");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "coverage");
        return [.. recipe.Suggest(modlist.Context(skirt), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
