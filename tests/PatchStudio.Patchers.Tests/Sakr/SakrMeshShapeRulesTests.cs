// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.Sakr;

public sealed class SakrMeshShapeRulesTests
{
    private readonly Fallout4Mod _sakr = new(ModKey.FromFileName("SkimpyArmorKeywordResource.esm"), Fallout4Release.Fallout4);

    public SakrMeshShapeRulesTests()
    {
        foreach (var id in new[] { "sakr_kwd_pantsThong", "sakr_kwd_pantyThong", "sakr_kwd_pantsShorts", "sakr_kwd_topTagTight", "sakr_kwd_topTagTankTop", "sakr_kwd_topTagSheer", "sakr_kwd_topFull", "sakr_kwd_armorTopFull", "sakr_kwd_armorTopBreast", "sakr_kwd_shoesHighHeels", "sakr_kwd_shoesKillerHeels", "sakr_kwd_pantsTagTight", "sakr_kwd_pantsHotPants", "sakr_kwd_skirtLong", "sakr_kwd_skirtShort", "sakr_kwd_skirtMini", "sakr_kwd_skirtMicro", "sakr_kwd_topCleavage", "sakr_kwd_skirtTagTight", "sakr_kwd_braMicroBikini", "sakr_kwd_braTagSheer" })
        {
            _sakr.Keywords.AddNew(id);
        }
    }

    [Theory]
    [InlineData(0.3, true)]
    [InlineData(0.8, false)]
    public void AMicroBikiniLeavingMostOfEachNippleShowingIsTaggedSheer(double nipples, bool sheer) =>
        Suggested(new() { [LeftNipple] = nipples, [RightNipple] = nipples, [Breasts] = 0.15 }).Contains("sakr:sakr_kwd_braTagSheer").ShouldBe(sheer);

    [Theory]
    [InlineData(0.05, true)]
    [InlineData(0, false)]
    public void AMicroBikiniPutsSomethingOnEachNipple(double nipples, bool micro) =>
        Suggested(new() { [LeftNipple] = nipples, [RightNipple] = nipples, [Breasts] = 0.15 }).Contains("sakr:sakr_kwd_braMicroBikini").ShouldBe(micro);

    [Fact]
    public void ThongCutPantsAreThongPantsThoughTheirStripCoversTheRearBetweenTheButtocks()
    {
        var suggested = Suggested(new() { [Vulva] = 1, [Rear] = 1, [ButtCleft] = 1, [PelvisFront] = 1, [BellyFront] = 1, [Body] = 0.5 });

        suggested.ShouldContain("sakr:sakr_kwd_pantsThong");
        suggested.ShouldNotContain("sakr:sakr_kwd_pantyThong");
    }

    [Fact]
    public void AThongPantyIsAPantyNotThongPants()
    {
        var suggested = Suggested(new() { [Vulva] = 1, [Rear] = 1, [ButtCleft] = 1, [PelvisFront] = 1, [Body] = 0.1 });

        suggested.ShouldContain("sakr:sakr_kwd_pantyThong");
        suggested.ShouldNotContain("sakr:sakr_kwd_pantsThong");
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(10, false)]
    public void AThongPantyLiesOnTheCrotch(float gap, bool panty) =>
        Suggested(new() { [Vulva] = 1, [Rear] = 1, [ButtCleft] = 1, [PelvisFront] = 1, [Body] = 0.1, Gaps = { [Vulva] = gap } }).Contains("sakr:sakr_kwd_pantyThong").ShouldBe(panty);

    [Fact]
    public void PantsCoveringTheButtocksBottomAreNotThongPants() =>
        Suggested(new() { [Vulva] = 1, [Rear] = 1, [ButtLowerHalf] = 1, [BellyFront] = 1 }).ShouldNotContain("sakr:sakr_kwd_pantsThong");

    [Fact]
    public void ShortsWhoseLegsEndHighOnTheThighAreShorts() =>
        Suggested(new() { [Vulva] = 1, [Rear] = 1, [BetweenThighs] = 1, [LeftHip] = 1, [RightHip] = 1, [InnerThighsTop] = 1, [Buttocks] = 1 }).ShouldContain("sakr:sakr_kwd_pantsShorts");

    [Fact]
    public void ClothOpenBetweenTheThighsTopsIsNoShorts() =>
        Suggested(new() { [Vulva] = 1, [Rear] = 1, [BetweenThighs] = 1, [LeftHip] = 1, [RightHip] = 1, [Buttocks] = 1 }).ShouldNotContain("sakr:sakr_kwd_pantsShorts");

    [Fact]
    public void ATopHuggingTheChestIsTightThoughItBaresTheBackAndStandsOffTheBreasts() =>
        Suggested(new() { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [Belly] = 1, Gaps = { [Breasts] = 1.5f, [Chest] = 0.5f } }).ShouldContain("sakr:sakr_kwd_topTagTight");

    [Fact]
    public void ATopStandingOffTheChestIsNotTightThoughItHugsTheBreasts() =>
        Suggested(new() { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [Belly] = 1, [ChestBack] = 1, Gaps = { [Breasts] = 0.5f, [Chest] = 1.2f } }).ShouldNotContain("sakr:sakr_kwd_topTagTight");

    [Fact]
    public void ASleevelessTopIsATankTop() =>
        Suggested(new() { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [Belly] = 1, Gaps = { [Chest] = 2 } }).ShouldContain("sakr:sakr_kwd_topTagTankTop");

    [Fact]
    public void ASleevelessPlateCarrierIsArmorNotATankTop() =>
        Suggested(new() { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [Belly] = 1, Gaps = { [Chest] = 2 }, Solid = { Chest } }).ShouldNotContain("sakr:sakr_kwd_topTagTankTop");

    [Fact]
    public void ASleevedCoatStandingSolidOffTheChestIsATopNotArmor()
    {
        var coat = new FakeMeshShape { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [ChestBack] = 1, [Belly] = 1, [BellyFrontWhole] = 1, [LeftUpperArm] = 1, [RightUpperArm] = 1, Gaps = { [Chest] = 2 }, Solid = { Chest } };
        foreach (var neckline in Garments.Cleavage.Checks)
        {
            coat[neckline] = 1;
        }

        var suggested = Suggested(coat);

        suggested.ShouldContain("sakr:sakr_kwd_topFull");
        suggested.ShouldNotContain("sakr:sakr_kwd_armorTopFull");
    }

    [Fact]
    public void AKeyholeUnderACollarIsCleavage()
    {
        var top = new FakeMeshShape { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [Belly] = 1, [LeftUpperArm] = 1, [RightUpperArm] = 1 };
        foreach (var (i, neckline) in Garments.Cleavage.Checks.Index())
        {
            top[neckline] = i is 1 or 2 ? 0 : 1;
        }

        var suggested = Suggested(top);

        suggested.ShouldContain("sakr:sakr_kwd_topCleavage");
        suggested.ShouldNotContain("sakr:sakr_kwd_topFull");
    }

    [Fact]
    public void ASleevelessOutfitDownOverThePelvisStandingSolidOffTheChestIsATopNotArmor()
    {
        var outfit = new FakeMeshShape { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [ChestBack] = 1, [Belly] = 1, [BellyFrontWhole] = 1, [Pelvis] = 1, Gaps = { [Chest] = 2 }, Solid = { Chest } };
        foreach (var neckline in Garments.Cleavage.Checks)
        {
            outfit[neckline] = 1;
        }

        var suggested = Suggested(outfit);

        suggested.ShouldContain("sakr:sakr_kwd_topFull");
        suggested.ShouldNotContain("sakr:sakr_kwd_armorTopFull");
    }

    [Theory]
    [InlineData(0.4, true)]
    [InlineData(0, false)]
    public void ATopAllSheerIsShapedByItsSheerCloth(double sheer, bool full)
    {
        var top = new FakeMeshShape { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [Belly] = 1, Sheer = { [Breasts] = 0.4, [LeftNipple] = 0.4, [RightNipple] = 0.4, [Chest] = 0.4, [Belly] = 0.4 } };
        if (sheer == 0)
        {
            top.Sheer.Clear();
            top[Breasts] = 0;
            top[LeftNipple] = 0;
            top[RightNipple] = 0;
        }
        foreach (var neckline in Garments.Cleavage.Checks)
        {
            top[neckline] = 1;
        }

        Suggested(top).Contains("sakr:sakr_kwd_topFull").ShouldBe(full);
    }

    [Fact]
    public void ASheerTopStandingSolidOffTheChestIsSheerClothesNotArmor() =>
        Suggested(new() { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [Belly] = 1, Gaps = { [Chest] = 2 }, Solid = { Chest }, Sheer = { [Chest] = 0.4, [Breasts] = 0.4 } }).ShouldContain("sakr:sakr_kwd_topTagSheer");

    [Theory]
    [InlineData(0.3, "sakr:sakr_kwd_armorTopBreast")]
    [InlineData(1, "sakr:sakr_kwd_armorTopFull")]
    public void AnArmorTopIsFullOnlyWhereItCoversTheBellyBelowItsTop(double belly, string armor)
    {
        var suggested = Suggested(new() { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [Chest] = 1, [ChestBack] = 1, [BellyFront] = 1, [BellyFrontWhole] = belly, Gaps = { [Chest] = 2 }, Solid = { Chest } });

        suggested.Where(t => t.StartsWith("sakr:sakr_kwd_armorTop", StringComparison.Ordinal)).ShouldBe([armor]);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void ATopOrArmorTopCoversTheNipples(double nipples, bool top)
    {
        var vest = Suggested(new() { [Breasts] = 1, [LeftNipple] = nipples, [RightNipple] = nipples, [Chest] = 1, [Belly] = 1, Gaps = { [Chest] = 2 } });
        var plate = Suggested(new() { [Breasts] = 1, [LeftNipple] = nipples, [RightNipple] = nipples, [Chest] = 1, [ChestBack] = 1, [BellyFront] = 1, [BellyFrontWhole] = 1, Gaps = { [Chest] = 2 }, Solid = { Chest } });

        vest.Contains("sakr:sakr_kwd_topTagTankTop").ShouldBe(top);
        plate.Contains("sakr:sakr_kwd_armorTopFull").ShouldBe(top);
    }

    [Fact]
    public void AFrameworkHeightGivesNoHeelsToShoesMeasuredFlat()
    {
        var flat = new FakeMeshShape { [Body] = 0.5, Heel = 5 };
        foreach (var step in LeftUnderFoot.Concat(RightUnderFoot))
        {
            flat[step] = 1;
        }

        Suggested(flat).ShouldNotContain("sakr:sakr_kwd_shoesHighHeels");
    }

    [Fact]
    public void AFrameworkHeightGivesHeelsWhereNothingUnderTheFootIsMeasured() =>
        Suggested(new() { [Body] = 0.5, Heel = 5 }).ShouldContain("sakr:sakr_kwd_shoesHighHeels");

    [Fact]
    public void AFrameworkHeightDecidesTheHeelsOverTheShoesShape()
    {
        var suggested = Suggested(RaisedBy(5, framework: 9));

        suggested.ShouldContain("sakr:sakr_kwd_shoesKillerHeels");
        suggested.ShouldNotContain("sakr:sakr_kwd_shoesHighHeels");
    }

    [Fact]
    public void TheShoesShapeDecidesTheHeelsWithNoFramework()
    {
        var suggested = Suggested(RaisedBy(5, framework: null));

        suggested.ShouldContain("sakr:sakr_kwd_shoesHighHeels");
        suggested.ShouldNotContain("sakr:sakr_kwd_shoesKillerHeels");
    }

    [Theory]
    [InlineData(0.5f, true)] // fitted to the knee, flaring below it
    [InlineData(2f, false)] // wide from the thigh down
    public void LongPantsAreTightOnlyFittedDownToTheKnee(float lowThigh, bool tight)
    {
        var pants = new FakeMeshShape { [Vulva] = 1, [Rear] = 1, [BetweenThighs] = 1, [LeftHip] = 1, [RightHip] = 1, [ButtCleftLow] = 1, Gaps = { [ButtCleftLow] = 0.3f } };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            pants[leg.InnerThigh] = 1;
            foreach (var (_, step) in leg.Hem().Steps)
            {
                pants[step] = 1;
                pants.Gaps[step] = 2.5f;
            }
            pants[leg.AroundThigh(0.85f)] = 1;
            pants.Gaps[leg.AroundThigh(0.85f)] = lowThigh;
        }

        Suggested(pants).Contains("sakr:sakr_kwd_pantsTagTight").ShouldBe(tight);
    }

    [Theory]
    [InlineData(0.8, "sakr:sakr_kwd_pantsHotPants")]
    [InlineData(0.2, "sakr:sakr_kwd_pantsThong")]
    public void HotPantsCoverTheButtocksTopAndThongPantsOnlyStripIt(double top, string pants)
    {
        var suggested = Suggested(new() { [Vulva] = 1, [Seat] = 1, [Rear] = 1, [BellyFront] = 1, [LeftHip] = 1, [RightHip] = 1, [Buttocks] = 0.4, [ButtUpperHalf] = top });

        suggested.Where(t => t is "sakr:sakr_kwd_pantsHotPants" or "sakr:sakr_kwd_pantsThong").ShouldBe([pants]);
    }

    [Theory]
    [InlineData(0.95, 0.25, 0, "sakr:sakr_kwd_skirtLong")]
    [InlineData(0.95, 0.05, 1, "sakr:sakr_kwd_skirtShort")]
    [InlineData(0.25, 0.05, 0, "sakr:sakr_kwd_skirtMini")]
    [InlineData(0.05, 0.05, 0, "sakr:sakr_kwd_skirtMicro")]
    [InlineData(0.15, 0.1, 1, "sakr:sakr_kwd_skirtMini")] // a step apart, so not disagreeing
    public void ASkirtWhoseLegsDisagreeIsOneLengthLongerThanItsShorterSide(double left, double right, double buttocks, string skirt)
    {
        var worn = new FakeMeshShape { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = 1, [Buttocks] = buttocks };
        foreach (var (leg, length) in new[] { (Leg.Left, left), (Leg.Right, right) })
        {
            foreach (var (_, step) in leg.Hem().Steps.Where(s => s.At <= length))
            {
                worn[step] = 1;
            }
        }

        Suggested(worn).Where(t => t.StartsWith("sakr:sakr_kwd_skirt", StringComparison.Ordinal)).ShouldBe([skirt]);
    }

    [Theory]
    [InlineData(0, 0.5f, true)]
    [InlineData(1, 0.5f, false)] // shorts' leg walls
    [InlineData(1, 5f, true)] // a skirt's lining hanging between the legs
    public void LooseShortsAreNoSkirt(double innerThighsTop, float gap, bool skirt)
    {
        var worn = new FakeMeshShape { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = 1, [Buttocks] = 1, [InnerThighsTop] = innerThighsTop, Gaps = { [InnerThighsTop] = gap } };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            foreach (var (_, step) in leg.Hem().Steps.Where(s => s.At <= 0.1))
            {
                worn[step] = 1;
            }
        }

        Suggested(worn).Contains("sakr:sakr_kwd_skirtMini").ShouldBe(skirt);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void PanelsToTheAnklesAreALongSkirtTightWhereSlitUpToABaredHip(double leftHip, bool slit)
    {
        var dress = new FakeMeshShape { [LeftHip] = leftHip, [RightHip] = 1, [PelvisFrontLow] = 1, [ButtLowerHalf] = 1, [Buttocks] = 1 };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            foreach (var (_, step) in leg.PanelHem().Steps)
            {
                dress[step] = 0.35;
            }
        }

        var suggested = Suggested(dress);

        suggested.ShouldContain("sakr:sakr_kwd_skirtLong");
        suggested.Contains("sakr:sakr_kwd_skirtTagTight").ShouldBe(slit);
        suggested.Count(t => t is "sakr:sakr_kwd_skirtLong" or "sakr:sakr_kwd_skirtShort" or "sakr:sakr_kwd_skirtMini" or "sakr:sakr_kwd_skirtMicro").ShouldBe(1);
    }

    // the heel lifted, falling to the toes on the ground
    private static FakeMeshShape RaisedBy(float heel, float? framework)
    {
        var shoes = new FakeMeshShape { [Body] = 0.5, Heel = framework };
        foreach (var steps in new[] { LeftUnderFoot, RightUnderFoot })
        {
            for (var i = 0; i < steps.Count; i++)
            {
                shoes.Soles[steps[i]] = heel * (1 - ((float)i / (steps.Count - 1)));
            }
        }
        return shoes;
    }

    [Theory]
    [InlineData(BipedObjectFlag.TorsoArmor, true)]
    [InlineData(BipedObjectFlag.TorsoUnderArmor, false)]
    public void TheArmorKeywordMakesAnArmorTopOnlyInAnArmorSlot(BipedObjectFlag slot, bool armor)
    {
        var keyword = _sakr.Keywords.AddNew("ObjectTypeArmor");
        var suggested = Suggested(new() { [Breasts] = 1, [LeftNipple] = 1, [RightNipple] = 1, [ChestBack] = 1, [BellyFrontWhole] = 1 }, piece =>
        {
            piece.Keywords = [keyword.ToLink()];
            piece.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = slot };
        });

        suggested.Contains("sakr:sakr_kwd_armorTopFull").ShouldBe(armor);
    }

    private List<string> Suggested(FakeMeshShape meshShape, Action<Armor>? shape = null)
    {
        var pants = _sakr.Armors.AddNew("Pants");
        shape?.Invoke(pants);
        var modlist = new TestModlist(GameRelease.Fallout4, _sakr) { MeshShape = meshShape };
        var recipe = BuiltPatchers.Open("sakr", modlist).Recipes.ShouldHaveSingleItem().RulesAlone();
        return [.. recipe.Suggest(modlist.Context(pants), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
