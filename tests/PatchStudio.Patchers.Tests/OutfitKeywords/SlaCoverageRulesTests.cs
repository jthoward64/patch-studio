// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class SlaCoverageRulesTests
{
    private readonly SkyrimMod _skyrim = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _sla = new(ModKey.FromFileName("SexLabAroused.esm"), SkyrimRelease.SkyrimSE);

    public SlaCoverageRulesTests()
    {
        _skyrim.Keywords.Add(new Keyword(new FormKey(_skyrim.ModKey, 0x6C0EC), SkyrimRelease.SkyrimSE) { EditorID = "ArmorCuirass" });
        foreach (var (id, editorId) in new[] { (0x8F3FDu, "SLA_ArmorTransparent"), (0x8F40Fu, "SLA_MicroSkirt"), (0x8F3FFu, "SLA_ArmorCapeMini"), (0x8F40Du, "SLA_FullSkirt"), (0x8F40Eu, "SLA_MiniSkirt"), (0x8F326u, "SLA_KillerHeels"), (0x8E856u, "SLA_Brabikini"), (0x8F40Au, "SLA_PastiesNipple"), (0x8EDC1u, "SLA_PantiesNormal"), (0x8EDC2u, "SLA_ThongLowleg") })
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
        var worn = new FakeCoverage { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = 1 };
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
        var worn = new FakeCoverage { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = 1 };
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
        var flat = new FakeCoverage { [Body] = 0.05, Heel = 5 };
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

    private List<string> Suggested(FakeCoverage coverage)
    {
        var item = _sla.Armors.AddNew("Item");
        item.Keywords = [_skyrim.Keywords.Single().ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _sla) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "coverage");
        return [.. recipe.Suggest(modlist.Context(item), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
