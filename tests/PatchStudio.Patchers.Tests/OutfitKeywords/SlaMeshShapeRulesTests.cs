// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class SlaMeshShapeRulesTests
{
    private readonly SkyrimMod _skyrim = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _sla = new(ModKey.FromFileName("SexLabAroused.esm"), SkyrimRelease.SkyrimSE);

    public SlaMeshShapeRulesTests()
    {
        _skyrim.Keywords.Add(new Keyword(new FormKey(_skyrim.ModKey, 0x6C0EC), SkyrimRelease.SkyrimSE) { EditorID = "ArmorCuirass" });
        foreach (var (id, editorId) in new[] { (0x8F3FDu, "SLA_ArmorTransparent"), (0x8F40Fu, "SLA_MicroSkirt"), (0x8F3FFu, "SLA_ArmorCapeMini"), (0x8F40Du, "SLA_FullSkirt"), (0x8F40Eu, "SLA_MiniSkirt"), (0x8F326u, "SLA_KillerHeels"), (0x8E856u, "SLA_Brabikini"), (0x8F40Au, "SLA_PastiesNipple"), (0x8EDC1u, "SLA_PantiesNormal"), (0x8EDC2u, "SLA_ThongLowleg"), (0x8E858u, "SLA_ArmorSpendex"), (0x8FE9Fu, "SLA_HasLeggings"), (0x8FEA3u, "SLA_HasStockings"), (0x8C7F6u, "EroticArmor") })
        {
            _sla.Keywords.Add(new Keyword(new FormKey(_sla.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
    }

    [Theory]
    [InlineData(0.5, true)]
    [InlineData(0.25, true)]
    [InlineData(0.1, false)]
    [InlineData(1, false)]
    public void ABraIsTransparentByItsOwnClothThoughItCoversLittleOfTheBody(double sheer, bool transparent) =>
        Suggested(new() { [Breasts] = 1, [Body] = 0.05, Sheer = { [Breasts] = sheer, [Body] = sheer } }).Contains("outfit:SLA_ArmorTransparent").ShouldBe(transparent);

    [Theory]
    [InlineData(1, true)]
    [InlineData(10, false)]
    public void PantiesLieOnTheCrotchWhereALoinclothsFlapHangsOffIt(float gap, bool panties) =>
        Suggested(new() { [Vulva] = 1, [Buttocks] = 1, [Body] = 0.1, Gaps = { [Vulva] = gap } }).Contains("outfit:SLA_PantiesNormal").ShouldBe(panties);

    [Fact]
    public void FullBackedPantiesWithBareHipsAreNormalPantiesNotLowLeg() =>
        Suggested(new() { [Vulva] = 1, [Buttocks] = 1, [Body] = 0.1 }).Where(k => k.StartsWith("outfit:SLA_Panties", StringComparison.Ordinal) || k.StartsWith("outfit:SLA_Thong", StringComparison.Ordinal))
            .ShouldBe(["outfit:SLA_PantiesNormal"]);

    [Fact]
    public void SheerPantiesAreTransparent() =>
        Suggested(new() { [Vulva] = 1, [Body] = 0.03, Sheer = { [Vulva] = 0.5 } }).ShouldContain("outfit:SLA_ArmorTransparent");

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void ASkirtHangsInFrontOfTheCrotchWhereAPanelAtTheHipDoesNot(double front, bool skirt) =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = front }).Contains("outfit:SLA_MicroSkirt").ShouldBe(skirt);

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void ACapeHangsFromTheShouldersWhereABackpackSitsOnTheBack(double shoulders, bool cape) =>
        Suggested(new() { [ChestBack] = 1, [Shoulders] = shoulders, Gaps = { [ChestBack] = 3 } }).Contains("outfit:SLA_ArmorCapeMini").ShouldBe(cape);

    [Theory]
    [InlineData(0.15, 1, "outfit:SLA_FullSkirt")]
    [InlineData(0.3, 0.45, "outfit:SLA_MiniSkirt")]
    public void ASkirtSlitUpTheFrontIsAsLongAsItsPanelsWhereAFlaredOneKeepsItsHem(double round, double panels, string skirt)
    {
        var worn = new FakeMeshShape { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = 1 };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            foreach (var (_, step) in leg.Hem().Steps.Where(s => s.At <= round))
            {
                worn[step] = 1;
            }
            foreach (var (_, step) in leg.PanelHem().Steps.Where(s => s.At <= panels))
            {
                worn[step] = 1;
            }
        }

        Suggested(worn).Where(t => t.EndsWith("Skirt", StringComparison.Ordinal)).ShouldBe([skirt]);
    }

    [Theory]
    [InlineData(0.85, 0.25, "outfit:SLA_FullSkirt")]
    [InlineData(0.3, 0.25, "outfit:SLA_MiniSkirt")]
    [InlineData(0.05, 0.05, "outfit:SLA_MicroSkirt")]
    public void ASkirtTakesOneLengthFromBothLegs(double left, double right, string skirt)
    {
        var worn = new FakeMeshShape { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = 1 };
        foreach (var (leg, length) in new[] { (Leg.Left, left), (Leg.Right, right) })
        {
            foreach (var (_, step) in leg.Hem().Steps.Where(s => s.At <= length))
            {
                worn[step] = 1;
            }
        }

        Suggested(worn).Where(t => t.EndsWith("Skirt", StringComparison.Ordinal)).ShouldBe([skirt]);
    }

    [Fact]
    public void AFrameworkHeightGivesNoHeelsToShoesMeasuredFlat()
    {
        var flat = new FakeMeshShape { [Body] = 0.05, Heel = 5 };
        foreach (var step in LeftUnderFoot.Concat(RightUnderFoot))
        {
            flat.Soles[step] = 0;
        }

        Suggested(flat).ShouldNotContain("outfit:SLA_KillerHeels");
    }

    [Fact]
    public void PatchesOverTheNipplesHeldOnByNothingArePastiesNotABikiniTop()
    {
        var suggested = Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.4 });

        suggested.ShouldContain("outfit:SLA_PastiesNipple");
        suggested.ShouldNotContain("outfit:SLA_Brabikini");
    }

    [Fact]
    public void AStringRoundTheBackMakesItABikiniTopNotPasties()
    {
        var suggested = Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1, [Breasts] = 0.4, [UpperBack] = 0.05 });

        suggested.ShouldContain("outfit:SLA_Brabikini");
        suggested.ShouldNotContain("outfit:SLA_PastiesNipple");
    }

    [Theory]
    [InlineData(0.1f, true)]
    [InlineData(0.4f, false)]
    public void SpandexLiesOnTheSkinWhereOrdinaryClothesStandOffIt(float gap, bool spandex) =>
        Suggested(new() { [Body] = 0.9, Gaps = { [Body] = gap } }).Contains("outfit:SLA_ArmorSpendex").ShouldBe(spandex);

    [Fact]
    public void LeggingsLyingOnTheSkinAreLeggingsAndSpandexOnlyAsTheBodySlotsOutfit()
    {
        var suggested = Suggested(Legs(gap: 0.1f, betweenThighs: 1));

        suggested.ShouldNotContain("outfit:SLA_ArmorSpendex");
        suggested.ShouldContain("outfit:SLA_HasLeggings");
        suggested.ShouldNotContain("outfit:SLA_HasStockings");
        Suggested(Legs(gap: 0.1f, betweenThighs: 1), body: true).ShouldContain("outfit:SLA_ArmorSpendex");
    }

    [Fact]
    public void StockingsLyingOnTheSkinAreNoSpandex()
    {
        var suggested = Suggested(Legs(gap: 0.1f, betweenThighs: 0));

        suggested.ShouldContain("outfit:SLA_HasStockings");
        suggested.ShouldNotContain("outfit:SLA_ArmorSpendex");
    }

    [Fact]
    public void ABootsSolidLegIsNoStocking()
    {
        var boots = Legs(gap: 0.5f, betweenThighs: 0);
        boots.Solid.Add(Leg.Left.AroundCalf(0.5f));
        boots.Solid.Add(Leg.Right.AroundCalf(0.5f));

        Suggested(boots).ShouldNotContain("outfit:SLA_HasStockings");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABodyPieceBaringTheBreastsAndCrotchIsLeftForTheUserToCallErotic(bool shipped) =>
        Suggested(new() { [Body] = 0.3 }, body: true, shipped: shipped).ShouldNotContain("outfit:EroticArmor");

    // both legs covered from the thigh to the calf this far off the skin
    private static FakeMeshShape Legs(float gap, double betweenThighs)
    {
        var legs = new FakeMeshShape { [InnerThighsTop] = betweenThighs };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            foreach (var check in new[] { leg.AroundThigh(0.5f), leg.AroundThigh(0.9f), leg.AroundCalf(0.5f) })
            {
                legs[check] = 1;
                legs.Gaps[check] = gap;
            }
        }
        return legs;
    }

    // the rules alone unless shipped, which runs the recipe as the app does, the learned model with them
    private List<string> Suggested(FakeMeshShape meshShape, bool body = false, bool shipped = false)
    {
        var item = _sla.Armors.AddNew("Item");
        item.Keywords = [_skyrim.Keywords.Single().ToLink()];
        if (body)
        {
            item.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        }
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _sla) { MeshShape = meshShape };
        var meshShapeRecipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "mesh-shape");
        var recipe = shipped ? meshShapeRecipe : meshShapeRecipe.RulesAlone();
        return [.. recipe.Suggest(modlist.Context(item), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
