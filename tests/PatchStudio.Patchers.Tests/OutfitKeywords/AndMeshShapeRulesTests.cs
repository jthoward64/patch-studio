// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Patching;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class AndMeshShapeRulesTests
{
    private readonly SkyrimMod _andd = new(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);

    public AndMeshShapeRulesTests()
    {
        foreach (var (id, editorId) in new[] { (0x824u, "AND_Microskirt"), (0x80Au, "AND_CString"), (0x805u, "AND_Underwear"), (0x822u, "AND_PelvicCurtain"), (0x80Cu, "AND_AssCurtain"), (0x821u, "AND_Miniskirt"), (0x806u, "AND_ChestCurtain"), (0x83Bu, "AND_ArmorTop_NoCover"), (0x817u, "AND_ShowgirlSkirt"), (0x810u, "AND_PelvicFlashRiskLow"), (0x80Du, "AND_PelvicFlashRisk"), (0x80Fu, "AND_PelvicFlashRiskHigh"), (0x80Eu, "AND_PelvicFlashRiskExtreme"), (0x81Au, "AND_PelvicFlashRiskUltra"), (0x82Cu, "AND_ArmorBottom"), (0x83Fu, "AND_ArmorBottomT_Low"), (0x804u, "AND_Bra"), (0x849u, "AND_BraT_Low"), (0x81Du, "AND_BraT"), (0x826u, "AND_NipplePasties"), (0x825u, "AND_NearlyNaked"), (0x876u, "AND_EffectivelyNaked"), (0x887u, "AND_NearlyNaked_Male"), (0x888u, "AND_NipplePasties_Male"), (0x839u, "AND_Bra_NoCover"), (0x82Au, "AND_ArmorTop"), (0x828u, "AND_Hotpants") })
        {
            _andd.Keywords.Add(new Keyword(new FormKey(_andd.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
    }

    [Fact]
    public void PatchesOverTheNipplesHeldOnByNothingArePastiesNotABra()
    {
        var suggested = Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.4 });

        suggested.ShouldContain("outfit:AND_NipplePasties");
        suggested.ShouldNotContain(t => t.StartsWith("outfit:AND_Bra", StringComparison.Ordinal));
    }

    [Fact]
    public void MenGetPastiesByTheSameShape() =>
        Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.4 }).ShouldContain("outfit:AND_NipplePasties_Male");

    [Fact]
    public void AHoodEdgeCatchingTheChestIsNotPastiesOnAMan() =>
        Suggested(new() { [Breasts] = 0.1 }).ShouldNotContain("outfit:AND_NipplePasties_Male");

    [Fact]
    public void AStrapRoundTheBackMakesItABraNotPasties()
    {
        var suggested = Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.4, [UpperBack] = 0.05 });

        suggested.ShouldContain("outfit:AND_Bra");
        suggested.ShouldNotContain("outfit:AND_NipplePasties");
    }

    [Fact]
    public void StudsOnTheNipplesOfABandOfArmorRoundTheChestAreNipplePasties() =>
        Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.34, [ChestBack] = 0.6, [UpperBack] = 0.7, Gaps = { [ChestBack] = 0.5f } }).ShouldContain("outfit:AND_NipplePasties");

    [Fact]
    public void CupsUnderTheBreastsMakeItABraNotPasties()
    {
        var suggested = Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.6, [BreastUndersides] = 1, Gaps = { [BreastUndersides] = 0.5f } });

        suggested.ShouldContain("outfit:AND_Bra");
        suggested.ShouldNotContain("outfit:AND_NipplePasties");
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0.4, false)]
    public void HotpantsCoverTheFrontBelowTheBeltWhereAThongWithPiecesAtTheHipsDoesNot(double front, bool hotpants)
    {
        var worn = new FakeMeshShape { [Vulva] = 1, [PelvisFrontUnderBelt] = front, [Leg.Left.AroundThigh(0.1f)] = 0.7, [Leg.Right.AroundThigh(0.1f)] = 0.7, [Buttocks] = 0.27 };

        Suggested(worn).Contains("outfit:AND_Hotpants").ShouldBe(hotpants);
    }

    [Fact]
    public void ATopPulledUpOffTheNipplesIsABraCoveringNothing()
    {
        var suggested = Suggested(new() { [Breasts] = 0.45, [UpperBack] = 0.5, [ChestBack] = 0.45 });

        suggested.ShouldContain("outfit:AND_Bra_NoCover");
        suggested.ShouldNotContain("outfit:AND_Bra");
    }

    [Fact]
    public void ShoulderPiecesAloneAreNoBra() =>
        Suggested(new() { [ChestBack] = 0.13, [UpperBack] = 0.2 }).ShouldNotContain(t => t.StartsWith("outfit:AND_Bra", StringComparison.Ordinal));

    [Fact]
    public void PauldronsStandingOffTheBackLeaveABraUnderThemABra() =>
        Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.6, [UpperBack] = 0.3, [ChestBack] = 0.6, Gaps = { [ChestBack] = 5 } }).ShouldContain("outfit:AND_Bra");

    [Fact]
    public void ABacklessLeotardIsATopNotPasties()
    {
        var suggested = Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.79, [BellyFront] = 0.9 });

        suggested.ShouldContain("outfit:AND_ArmorTop");
        suggested.ShouldNotContain("outfit:AND_NipplePasties");
    }

    [Fact]
    public void PastiesWornWithAHarnessArePastiesStill() =>
        Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.2, [Belly] = 0.3, [Body] = 0.3 }).ShouldContain("outfit:AND_NipplePasties");

    [Fact]
    public void SheerCupsHideTheNipplesSoTheBraIsNeitherPastiesNorNaked()
    {
        MeshShapeCheck[] cups = [LeftNipple, RightNipple, Breasts, BreastUndersides, UpperBack];
        var bra = new FakeMeshShape { Sheer = cups.ToDictionary(c => c, _ => 0.5) };
        foreach (var check in cups)
        {
            bra[check] = 1;
        }

        var suggested = SuggestedInTheBodySlot(bra);

        suggested.ShouldContain("outfit:AND_BraT");
        suggested.ShouldNotContain(t => t == "outfit:AND_NipplePasties" || t.EndsWith("Naked", StringComparison.Ordinal));
    }

    [Fact]
    public void ClothNearlyClearHidesNothing()
    {
        MeshShapeCheck[] veil = [LeftNipple, RightNipple, Breasts, Vulva];
        var piece = new FakeMeshShape { Sheer = veil.ToDictionary(c => c, _ => 0.95) };
        foreach (var check in veil)
        {
            piece[check] = 1;
        }

        SuggestedInTheBodySlot(piece).ShouldContain("outfit:AND_EffectivelyNaked");
    }

    [Fact]
    public void ABodySlotPieceHidingNothingButCoveringSomeOfTheTorsoIsNearlyNaked()
    {
        var suggested = SuggestedInTheBodySlot(new() { [Chest] = 1, [Belly] = 1 });

        suggested.ShouldContain("outfit:AND_NearlyNaked");
        suggested.ShouldNotContain("outfit:AND_EffectivelyNaked");
    }

    [Fact]
    public void ADressCoveringMostOfTheTorsoIsNotNearlyNakedThoughItsNipplesReadBare() =>
        SuggestedInTheBodySlot(new() { [Chest] = 1, [Belly] = 1, [Pelvis] = 1, [Buttocks] = 1, [Breasts] = 0.6 }).ShouldNotContain(t => t.EndsWith("Naked", StringComparison.Ordinal));

    [Fact]
    public void AStrapHarnessCrossingTheNipplesButLeavingTheBreastsBareIsNearlyNaked() =>
        SuggestedInTheBodySlot(new() { [LeftNipple] = 0.6, [RightNipple] = 0.7, [Breasts] = 0.25, [Belly] = 0.2, [Chest] = 0.2 }).ShouldContain("outfit:AND_NearlyNaked");

    [Fact]
    public void ATinyBikiniTopHidingBothNipplesIsABraNotNaked()
    {
        var suggested = SuggestedInTheBodySlot(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.2, [UpperBack] = 0.1, [Chest] = 0.05 });

        suggested.ShouldContain("outfit:AND_Bra");
        suggested.ShouldNotContain("outfit:AND_Bra_NoCover");
        suggested.ShouldNotContain("outfit:AND_NearlyNaked");
    }

    [Fact]
    public void ATopPulledUpOffOneNippleIsABraCoveringNothing()
    {
        var suggested = Suggested(new() { [Breasts] = 0.45, [LeftNipple] = 0.06, [RightNipple] = 0.64, [UpperBack] = 0.5, [ChestBack] = 0.45 });

        suggested.ShouldContain("outfit:AND_Bra_NoCover");
        suggested.ShouldNotContain("outfit:AND_Bra");
    }

    [Fact]
    public void AMansHarnessHidingNeitherChestNorGroinIsNearlyNaked() =>
        SuggestedInTheBodySlot(new() { [Belly] = 0.5, [Chest] = 0.3 }).ShouldContain("outfit:AND_NearlyNaked_Male");

    [Fact]
    public void AMansShirtHidesHisChestSoIsNotNearlyNaked() =>
        SuggestedInTheBodySlot(new() { [ChestFront] = 1, [Chest] = 1, [Belly] = 1 }).ShouldNotContain("outfit:AND_NearlyNaked_Male");

    [Fact]
    public void ABodySlotPieceCoveringOnlyTheLegsIsEffectivelyNaked()
    {
        var suggested = SuggestedInTheBodySlot(new() { [Leg.Left.InnerThigh] = 1, [Leg.Right.InnerThigh] = 1, [Body] = 0.3 });

        suggested.ShouldContain("outfit:AND_EffectivelyNaked");
        suggested.ShouldNotContain("outfit:AND_NearlyNaked");
    }

    [Fact]
    public void APieceHidingNothingOutsideTheBodySlotIsNeitherNaked() =>
        Suggested(new() { [Chest] = 1, [Belly] = 1 }).ShouldNotContain(t => t.EndsWith("Naked", StringComparison.Ordinal));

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

    [Theory]
    [InlineData(1, true)]
    [InlineData(10, false)]
    public void UnderwearLiesOnTheCrotchWhereAFlapHangsOffIt(float gap, bool underwear) =>
        Suggested(new() { [Vulva] = 1, [Buttocks] = 1, [Body] = 0.2, Gaps = { [Vulva] = gap } }).Contains("outfit:AND_Underwear").ShouldBe(underwear);

    [Fact]
    public void ShortsLyingRoundTheTopsOfTheThighsAreNoUnderwear() =>
        Suggested(new() { [Vulva] = 1, [Buttocks] = 1, [Body] = 0.2, [Leg.Left.AroundThigh(0.1f)] = 1, [Leg.Right.AroundThigh(0.1f)] = 1, Gaps = { [Leg.Left.AroundThigh(0.1f)] = 0.5f, [Leg.Right.AroundThigh(0.1f)] = 0.5f } }).ShouldNotContain("outfit:AND_Underwear");

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void AFlapOverTrousersIsACurtainOnlyWhereTheTrousersAreSheer(double sheer, bool curtain)
    {
        var flap = Under(Trousers(), front: 0.67);
        flap[PelvisFrontOuter] = 1;
        flap.Sheer[PelvisFront] = sheer;

        Suggested(flap).Contains("outfit:AND_PelvicCurtain").ShouldBe(curtain);
    }

    [Fact]
    public void PantiesUnderPanelsClosingRoundTheHipsAreUnderwearNotTrousers()
    {
        var outfit = Trousers(legs: false);
        outfit[Vulva] = 1;
        outfit[Buttocks] = 1;

        var suggested = Suggested(outfit);
        suggested.ShouldContain("outfit:AND_Underwear");
        suggested.ShouldNotContain("outfit:AND_ArmorBottom");
    }

    [Fact]
    public void PantiesUnderASkirtHangingOverTheThighsAreUnderwear()
    {
        var outfit = new FakeMeshShape { [Vulva] = 1, [Buttocks] = 1, [Body] = 0.6 };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            outfit[leg.AroundThigh(0.1f)] = 1;
            outfit.Gaps[leg.AroundThigh(0.1f)] = 5;
        }

        Suggested(outfit).ShouldContain("outfit:AND_Underwear");
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void PantiesUnderAnOutfitAreUnderwearUnlessUnderAnOpaqueBottom(bool trousers, bool underwear)
    {
        var outfit = Trousers();
        if (!trousers)
        {
            outfit.Clear();
        }
        outfit[Vulva] = 1;
        outfit[Buttocks] = 1;
        outfit[Body] = 0.7;

        Suggested(outfit).Contains("outfit:AND_Underwear").ShouldBe(underwear);
    }

    [Fact]
    public void ARigidFlapOpenAtTheSidesIsAPelvicCurtainOverUnderwearBetweenTheThighs() =>
        Suggested(Under(new() { [PelvisFrontOuter] = 1, [Vulva] = 1, [BetweenThighs] = 1 }, front: 0.67)).ShouldContain("outfit:AND_PelvicCurtain");

    [Fact]
    public void PanelsOpenAtTheSidesBehindAreAnAssCurtain() =>
        Suggested(Under(new() { [ButtLowerHalfOuter] = 1, [RightOuterThigh] = 1 }, rear: 0.67)).ShouldContain("outfit:AND_AssCurtain");

    [Theory]
    [InlineData(0.22, false)]
    [InlineData(0.33, true)]
    public void AFlapInFrontIsAPelvicCurtainOnlyHangingPastTheCrotch(double front, bool curtain) =>
        Suggested(Under(new() { [PelvisFrontOuter] = 1 }, front)).Contains("outfit:AND_PelvicCurtain").ShouldBe(curtain);

    [Theory]
    [InlineData(0.67, 0.75, true)]
    [InlineData(0.89, 0.75, false)]
    [InlineData(0.67, 0.15, false)]
    [InlineData(0.67, 0.75, false, 1)]
    public void ALongDressClosedAtTheSidesWithItsFrontSlitUpTheMiddleIsAPelvicCurtainAsTrousersAndAShortDressAreNot(double front, double legs, bool curtain, double betweenThighs = 0) =>
        Suggested(Under(Hanging(new() { [PelvisFrontOuter] = 0.3, [LeftOuterThigh] = 1, [RightOuterThigh] = 1, [BetweenThighs] = betweenThighs }, legs), front)).Contains("outfit:AND_PelvicCurtain").ShouldBe(curtain);

    [Fact]
    public void ASkirtClosedRoundTheThighsWithSkinShowingUnderItIsAMiniskirtNotAPelvicCurtain()
    {
        var suggested = Suggested(new() { [PelvisFrontOuter] = 1, [ButtLowerHalfOuter] = 1, [LeftOuterThigh] = 1, [RightOuterThigh] = 1 });

        suggested.ShouldContain("outfit:AND_Miniskirt");
        suggested.ShouldNotContain("outfit:AND_PelvicCurtain");
    }

    [Fact]
    public void ASkirtClosedRoundTheThighsToNearTheKneeIsNoCurtain()
    {
        var suggested = Suggested(Hanging(new() { [PelvisFrontOuter] = 1, [ButtLowerHalfOuter] = 1, [LeftOuterThigh] = 1, [RightOuterThigh] = 1 }, 0.3));

        suggested.ShouldNotContain("outfit:AND_Miniskirt");
        suggested.ShouldNotContain("outfit:AND_PelvicCurtain");
    }

    [Fact]
    public void ASkirtClosedRoundTheThighsToNearTheKneeOverPantiesIsAnArmorBottomAndNoCurtain()
    {
        var skirt = Hanging(LongSkirt(outerThighs: 1), 0.3);
        skirt[PelvisFrontOuter] = 1;
        skirt[ButtLowerHalfOuter] = 1;
        skirt[PelvisBelow] = 1;

        var suggested = Suggested(skirt);
        suggested.ShouldContain("outfit:AND_ArmorBottom");
        suggested.ShouldNotContain("outfit:AND_Miniskirt");
        suggested.Where(t => t.Contains("FlashRisk", StringComparison.Ordinal)).ShouldBeEmpty();
    }

    [Fact]
    public void StripsOverTheBreastsHangingFreeBelowThemAreAChestCurtain() =>
        Suggested(new() { [BreastFronts] = 0.4, [BreastUndersides] = 0.6, Gaps = { [BreastUndersides] = 2 } }).ShouldContain("outfit:AND_ChestCurtain");

    [Fact]
    public void AHalterTiedAtTheNeckHangingFreeUnderTheBreastsIsAChestCurtainNotABra()
    {
        var suggested = Suggested(new() { [Breasts] = 0.8, [BreastFronts] = 0.9, [BreastUndersides] = 0.9, [BreastOuterSides] = 0.6, [LeftNipple] = 1, [RightNipple] = 1, [UpperBack] = 0.02, Gaps = { [BreastUndersides] = 3 } });

        suggested.ShouldContain("outfit:AND_ChestCurtain");
        suggested.ShouldNotContain("outfit:AND_Bra");
    }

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
    [InlineData(0, "outfit:AND_PelvicFlashRiskExtreme")]
    [InlineData(0.33, "outfit:AND_PelvicFlashRiskHigh")]
    [InlineData(0.44, "outfit:AND_PelvicFlashRiskHigh")]
    [InlineData(0.56, "outfit:AND_PelvicFlashRisk")]
    [InlineData(0.67, "outfit:AND_PelvicFlashRisk")]
    [InlineData(0.89, "outfit:AND_PelvicFlashRiskLow")]
    public void ACurtainTakesOneFlashRiskByHowSteepALookUpUnderItItHides(double front, string risk) =>
        Suggested(Under(new FakeMeshShape { [Body] = 0.5 }, front), "AND_PelvicCurtain").Where(t => t.Contains("PelvicFlashRisk", StringComparison.Ordinal)).ShouldBe([risk]);

    [Fact]
    public void ACurtainsMeasuredFlashRiskTakesThePlaceOfTheOneEveryCurtainIsGiven()
    {
        var panel = _andd.Armors.AddNew("Panel");
        var hanging = Under(new FakeMeshShape { [Body] = 0.5, [PelvisFrontOuter] = 1, [RightOuterThigh] = 1 }, front: 0.89);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { MeshShape = hanging };
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        var context = modlist.Context(panel);

        // both Recipes, as a run asks them
        var states = SuggestionStates.For(sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist,
            new SuggestionAsk(ByRules(sessions), Running: true, Sex: MaleFemaleGender.Female), TestContext.Current.CancellationToken);

        states.Select(s => s.Trait.QualifiedName).ShouldContain("outfit:AND_PelvicCurtain");
        states.Where(s => s.Trait.QualifiedName.Contains("FlashRisk", StringComparison.Ordinal)).Select(s => (s.Trait.QualifiedName, s.Clash))
            .ShouldBe([("outfit:AND_PelvicFlashRiskLow", null)]);
    }

    [Fact]
    public void ABrasMeasuredSeeThroughGradeTakesThePlaceOfThePlainOneItsNameSuggests()
    {
        var bra = _andd.Armors.AddNew("SilkBra");
        bra.Name = "Silk Bra";
        var sheer = new FakeMeshShape { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [UpperBack] = 0.2, Solid = [Breasts, LeftNipple, RightNipple], Sheer = { [Breasts] = 0.3 } };
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { MeshShape = sheer };
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        var context = modlist.Context(bra);

        var states = SuggestionStates.For(sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist,
            new SuggestionAsk(ByRules(sessions), Running: true, Sex: MaleFemaleGender.Female), TestContext.Current.CancellationToken);

        states.Where(s => s.Trait.Trait.Info.ExclusiveGroup == "AND/Bra").Select(s => (s.Trait.QualifiedName, s.Recipe.QualifiedName, s.Clash))
            .ShouldBe([("outfit:AND_BraT_Low", "outfit:mesh-shape", null)]);
    }

    [Fact]
    public void ABraWithNoMeshReadingKeepsThePlainOneItsNameSuggests()
    {
        var bra = _andd.Armors.AddNew("PlainBra");
        bra.Name = "Plain Bra";
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { MeshShape = new FakeMeshShape() };
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        var context = modlist.Context(bra);

        var states = SuggestionStates.For(sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist,
            new SuggestionAsk(ByRules(sessions), Running: true, Sex: MaleFemaleGender.Female), TestContext.Current.CancellationToken);

        states.Where(s => s.Trait.Trait.Info.ExclusiveGroup == "AND/Bra").Select(s => (s.Trait.QualifiedName, s.Clash)).ShouldBe([("outfit:AND_Bra", null)]);
    }

    [Fact]
    public void OpaqueClothBehindASheerLayerIsOnlyItsSeeThroughGrade()
    {
        MeshShapeCheck[] bottom = [PelvisFront, PelvisFrontUnderBelt, Rear, PelvisBelow, BetweenThighs, LeftHipUnderBelt, RightHipUnderBelt, Leg.Left.AroundThigh(0.1f), Leg.Right.AroundThigh(0.1f)];
        var robe = new FakeMeshShape { Solid = [.. bottom], Sheer = { [PelvisFront] = 0.3 }, Gaps = { [Leg.Left.AroundThigh(0.1f)] = 0.5f, [Leg.Right.AroundThigh(0.1f)] = 0.5f } };
        foreach (var check in bottom)
        {
            robe[check] = 1;
        }

        Suggested(robe).Where(t => t.StartsWith("outfit:AND_ArmorBottom", StringComparison.Ordinal)).ShouldBe(["outfit:AND_ArmorBottomT_Low"]);
    }

    [Fact]
    public void TrousersCoveringTheHipsBelowTheBeltAreAnArmorBottomWhateverShowsAboveIt()
    {
        var trousers = Trousers();
        trousers[PelvisFront] = 0.6;
        trousers[LeftHip] = 0.6;
        trousers[RightHip] = 0.6;

        Suggested(trousers).ShouldContain("outfit:AND_ArmorBottom");
    }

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

    private static FakeMeshShape LongSkirt(double outerThighs) => Hanging(
        new()
        {
            [PelvisFront] = 1,
            [PelvisFrontUnderBelt] = 1,
            [LeftHipUnderBelt] = 1,
            [RightHipUnderBelt] = 1,
            [Rear] = 1,
            [BetweenThighs] = 0,
            [LeftOuterThigh] = 1,
            [RightOuterThigh] = outerThighs,
        },
        0.9);

    // closed round the hips, under the crotch, front and back, and round the tops of the thighs; panties under panels
    // without the legs
    private static FakeMeshShape Trousers(bool legs = true)
    {
        var trousers = new FakeMeshShape
        {
            [PelvisFront] = 1,
            [PelvisFrontUnderBelt] = 1,
            [LeftHipUnderBelt] = 1,
            [RightHipUnderBelt] = 1,
            [Rear] = 1,
            [PelvisBelow] = 1,
            [BetweenThighs] = 1,
        };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            trousers[leg.AroundThigh(0.1f)] = legs ? 1 : 0;
            trousers.Gaps[leg.AroundThigh(0.1f)] = 0.5f;
        }
        return trousers;
    }

    // cloth before and behind the crotch hiding a look up under it this steep
    private static FakeMeshShape Under(FakeMeshShape meshShape, double front = 0, double rear = 0)
    {
        foreach (var (hem, steep) in new[] { (UnderCurtain("front", 0, ClothFilter.Opaque), front), (UnderCurtain("rear", 180, ClothFilter.Opaque), rear) })
        {
            foreach (var (_, step) in hem.Steps.Where(s => s.At <= steep))
            {
                meshShape[step] = 1;
            }
        }
        return meshShape;
    }

    // panels before and behind each leg reaching this far down it
    private static FakeMeshShape Hanging(FakeMeshShape meshShape, double hem)
    {
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            foreach (var (_, step) in leg.PanelHem().Steps.Where(s => s.At <= hem))
            {
                meshShape[step] = 1;
            }
        }
        return meshShape;
    }

    private List<string> Suggested(FakeMeshShape meshShape, params string[] keywords)
    {
        var skirt = _andd.Armors.AddNew("Skirt");
        skirt.Keywords = [.. keywords.Select(k => _andd.Keywords.Single(w => w.EditorID == k).ToLink())];
        return Suggested(skirt, meshShape);
    }

    private List<string> SuggestedInTheBodySlot(FakeMeshShape meshShape)
    {
        var piece = _andd.Armors.AddNew("Piece");
        piece.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.Clothing, FirstPersonFlags = BipedObjectFlag.Body };
        return Suggested(piece, meshShape);
    }

    // every Recipe, mesh shape's going by its rules: a faked reading is no mesh for the model to read
    private static IReadOnlyList<SessionRecipe> ByRules(PatcherSessions sessions) =>
        [.. sessions.Recipes.Select(r => r.Recipe.Info.Name == "mesh-shape" ? r with { Recipe = r.Recipe.RulesAlone() } : r)];

    private List<string> Suggested(Armor item, FakeMeshShape meshShape)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { MeshShape = meshShape };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "mesh-shape").RulesAlone();
        return [.. recipe.Suggest(modlist.Context(item), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
