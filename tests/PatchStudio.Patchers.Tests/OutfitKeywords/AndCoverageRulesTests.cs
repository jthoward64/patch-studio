// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Patching;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class AndCoverageRulesTests
{
    private readonly SkyrimMod _andd = new(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);

    public AndCoverageRulesTests()
    {
        foreach (var (id, editorId) in new[] { (0x824u, "AND_Microskirt"), (0x80Au, "AND_CString"), (0x805u, "AND_Underwear"), (0x822u, "AND_PelvicCurtain"), (0x80Cu, "AND_AssCurtain"), (0x821u, "AND_Miniskirt"), (0x806u, "AND_ChestCurtain"), (0x83Bu, "AND_ArmorTop_NoCover"), (0x817u, "AND_ShowgirlSkirt"), (0x810u, "AND_PelvicFlashRiskLow"), (0x80Du, "AND_PelvicFlashRisk"), (0x80Fu, "AND_PelvicFlashRiskHigh"), (0x80Eu, "AND_PelvicFlashRiskExtreme"), (0x81Au, "AND_PelvicFlashRiskUltra"), (0x82Cu, "AND_ArmorBottom"), (0x83Fu, "AND_ArmorBottomT_Low"), (0x804u, "AND_Bra"), (0x849u, "AND_BraT_Low") })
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

    [Theory]
    [InlineData(1, 1, 0.5, "outfit:AND_PelvicFlashRiskLow")]
    [InlineData(1, 0.5, 0, "outfit:AND_PelvicFlashRisk")]
    [InlineData(0, 1, 1, "outfit:AND_PelvicFlashRiskUltra")] // skin straight under, whatever covers further out
    public void ACurtainTakesOneFlashRiskByTheNarrowestRingShowingSkin(double five, double ten, double twenty, string risk)
    {
        var under = new FakeCoverage { [Body] = 0.5, [FlashRing(PelvisUnder, StraightDown, 5)] = five, [FlashRing(PelvisUnder, StraightDown, 10)] = ten, [FlashRing(PelvisUnder, StraightDown, 20)] = twenty };

        Suggested(under, "AND_PelvicCurtain").Where(t => t.Contains("FlashRisk", StringComparison.Ordinal)).ShouldBe([risk]);
    }

    [Fact]
    public void ACurtainsMeasuredFlashRiskTakesThePlaceOfTheOneEveryCurtainIsGiven()
    {
        var panel = _andd.Armors.AddNew("Panel");
        var hanging = new FakeCoverage { [Body] = 0.5, [PelvisFrontOuter] = 1, [RightOuterThigh] = 1, [FlashRing(PelvisUnder, StraightDown, 5)] = 1, [FlashRing(PelvisUnder, StraightDown, 10)] = 1, [FlashRing(PelvisUnder, StraightDown, 20)] = 1 };
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { Coverage = hanging };
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        var context = modlist.Context(panel);

        // both Recipes, as a run asks them
        var states = SuggestionStates.For(sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist,
            new SuggestionAsk([.. sessions.Recipes], Running: true, Sex: MaleFemaleGender.Female), TestContext.Current.CancellationToken);

        states.Select(s => s.Trait.QualifiedName).ShouldContain("outfit:AND_PelvicCurtain");
        states.Where(s => s.Trait.QualifiedName.Contains("FlashRisk", StringComparison.Ordinal)).Select(s => (s.Trait.QualifiedName, s.Clash))
            .ShouldBe([("outfit:AND_PelvicFlashRiskLow", null)]);
    }

    [Fact]
    public void ABrasMeasuredSeeThroughGradeTakesThePlaceOfThePlainOneItsNameSuggests()
    {
        var bra = _andd.Armors.AddNew("SilkBra");
        bra.Name = "Silk Bra";
        var sheer = new FakeCoverage { [Breasts] = 1, Solid = [Breasts], Sheer = { [Breasts] = 0.3 } };
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { Coverage = sheer };
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        var context = modlist.Context(bra);

        var states = SuggestionStates.For(sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist,
            new SuggestionAsk([.. sessions.Recipes], Running: true, Sex: MaleFemaleGender.Female), TestContext.Current.CancellationToken);

        states.Where(s => s.Trait.Trait.Info.ExclusiveGroup == "AND/Bra").Select(s => (s.Trait.QualifiedName, s.Recipe.QualifiedName, s.Clash))
            .ShouldBe([("outfit:AND_BraT_Low", "outfit:coverage", null)]);
    }

    [Fact]
    public void ABraWithNoMeshReadingKeepsThePlainOneItsNameSuggests()
    {
        var bra = _andd.Armors.AddNew("PlainBra");
        bra.Name = "Plain Bra";
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { Coverage = new FakeCoverage() };
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        var context = modlist.Context(bra);

        var states = SuggestionStates.For(sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist,
            new SuggestionAsk([.. sessions.Recipes], Running: true, Sex: MaleFemaleGender.Female), TestContext.Current.CancellationToken);

        states.Where(s => s.Trait.Trait.Info.ExclusiveGroup == "AND/Bra").Select(s => (s.Trait.QualifiedName, s.Clash)).ShouldBe([("outfit:AND_Bra", null)]);
    }

    [Fact]
    public void OpaqueClothBehindASheerLayerIsOnlyItsSeeThroughGrade()
    {
        CoverageCheck[] bottom = [PelvisFront, PelvisFrontUnderBelt, Rear, PelvisBelow, BetweenThighs, LeftHipUnderBelt, RightHipUnderBelt];
        var robe = new FakeCoverage { Solid = [.. bottom], Sheer = { [PelvisFront] = 0.3 } };
        foreach (var check in bottom)
        {
            robe[check] = 1;
        }

        Suggested(robe).Where(t => t.StartsWith("outfit:AND_ArmorBottom", StringComparison.Ordinal)).ShouldBe(["outfit:AND_ArmorBottomT_Low"]);
    }

    [Fact]
    public void TrousersCoveringTheHipsBelowTheBeltAreAnArmorBottomWhateverShowsAboveIt() =>
        Suggested(new() { [PelvisFront] = 0.6, [LeftHip] = 0.6, [RightHip] = 0.6, [PelvisFrontUnderBelt] = 1, [LeftHipUnderBelt] = 1, [RightHipUnderBelt] = 1, [Rear] = 1, [PelvisBelow] = 1, [BetweenThighs] = 1 })
            .ShouldContain("outfit:AND_ArmorBottom");

    [Fact]
    public void ALongSkirtClosedRoundTheThighsIsAnArmorBottomThoughOpenBetweenThem() =>
        Suggested(LongSkirt(outerThighs: 1)).ShouldContain("outfit:AND_ArmorBottom");

    [Fact]
    public void ASkirtSplitAtTheSideIsNoArmorBottom() =>
        Suggested(LongSkirt(outerThighs: 0)).ShouldNotContain("outfit:AND_ArmorBottom");

    [Fact]
    public void TrouserLegsAreNoSkirtSoTrousersOpenBetweenTheThighsAreNoArmorBottom()
    {
        var trousers = LongSkirt(outerThighs: 1);
        trousers[Leg.Left.InnerThigh] = 1;
        trousers[Leg.Right.InnerThigh] = 1;

        Suggested(trousers).ShouldNotContain("outfit:AND_ArmorBottom");
    }

    private static FakeCoverage LongSkirt(double outerThighs) => new()
    {
        [PelvisFront] = 1,
        [PelvisFrontUnderBelt] = 1,
        [LeftHipUnderBelt] = 1,
        [RightHipUnderBelt] = 1,
        [Rear] = 1,
        [PelvisBelow] = 1,
        [BetweenThighs] = 0,
        [LeftOuterThigh] = 1,
        [RightOuterThigh] = outerThighs,
    };

    private static readonly BodyPoint PelvisUnder = new(BodyRegion.Pelvis, 0);
    private static readonly Aim StraightDown = new(0, -90);

    private List<string> Suggested(FakeCoverage coverage, params string[] keywords)
    {
        var skirt = _andd.Armors.AddNew("Skirt");
        skirt.Keywords = [.. keywords.Select(k => _andd.Keywords.Single(w => w.EditorID == k).ToLink())];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "coverage");
        return [.. recipe.Suggest(modlist.Context(skirt), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
