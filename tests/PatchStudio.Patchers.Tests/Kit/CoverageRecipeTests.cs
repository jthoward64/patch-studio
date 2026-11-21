// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class CoverageRecipeTests
{
    private static readonly CoverageCheck Front = new(new BodyPoint(BodyRegion.Chest), new Aim(0), new Cone(20, 4));
    private static readonly CoverageCheck Back = new(new BodyPoint(BodyRegion.Chest), new Aim(180), new Cone(20, 4));
    private static readonly CoverageCheck Low = new(new BodyPoint(BodyRegion.LeftCalf), new Aim(0), new Cone(20, 4));
    private static readonly CoverageRule Top = new("Top", MaleFemaleGender.Female, [new CoverageTerm(new CoverageShare("front", Front), AtLeast: 0.75), new CoverageTerm(new CoverageShare("back", Back), AtMost: 0.25)]);

    private static readonly string[] Defined = ["Top", "Curtain"];

    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void SuggestsAKeywordWhenEveryTermHoldsAndSaysWhy()
    {
        var suggestions = Recipe(new FakeCoverage { [Front] = 1, [Back] = 0.25 }, [Top]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Top", "front 100% covered, back 25% covered", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void ATermOutOfBoundsSuggestsNothing() =>
        Recipe(new FakeCoverage { [Front] = 0.5, [Back] = 0 }, [Top]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();

    [Fact]
    public void SuggestsAndMeasuresNothingUnlessRun()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0 };

        Recipe(coverage, [Top]).Suggest(Armor(), RecipeAsks.Shown()).ShouldBeEmpty();
        coverage.Measured.ShouldBeEmpty();
    }

    [Fact]
    public void MeasuresOnlyTheMeshesOfTheSexAsked()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0 };
        var men = Top with { Keyword = "Curtain", Sex = MaleFemaleGender.Male };

        Recipe(coverage, [Top, men]).Suggest(Armor(), RecipeAsks.Run() with { Sex = MaleFemaleGender.Male }).ShouldHaveSingleItem().Trait.ShouldBe("test:Curtain");
        coverage.Measured.Distinct().ShouldBe([MaleFemaleGender.Male]);
    }

    [Fact]
    public void DeclaresTheTraitOfEveryRuleWithALoadedKeyword() =>
        new CoverageRecipe(new RecipeInfo("c", "C"), new FakeCoverage(), [Top, Top with { Keyword = "Curtain" }], id => id == "Top" ? "test:Top" : null)
            .Traits.ShouldBe(new HashSet<string> { "test:Top" });

    [Fact]
    public void DismissedOrNotLoadedKeywordsAreNotSuggested()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0 };

        Recipe(coverage, [Top]).Suggest(Armor(), RecipeAsks.Run("test:Top")).ShouldBeEmpty();
        new CoverageRecipe(new RecipeInfo("c", "C"), coverage, [Top], _ => null).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();
    }

    [Fact]
    public void ARuleThatRequiresAKeywordWaitsForItAndSaysItHasIt()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0 };
        var rule = Top with { Requires = RecordTest.AnyKeyword("Curtain", "Cape") };

        Recipe(coverage, [rule]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();
        Recipe(coverage, [rule]).Suggest(Armor("Curtain"), RecipeAsks.Run()).ShouldHaveSingleItem().Reason.ShouldBe("Curtain or Cape, front 100% covered, back 0% covered");
    }

    [Fact]
    public void OutcomesWeighEveryRuleAndLeaveAGatedOneUnmeasured()
    {
        var gated = Top with { Keyword = "Curtain", Requires = RecordTest.AnyKeyword("Cape") };

        var outcomes = Recipe(new FakeCoverage { [Front] = 1, [Back] = 0 }, [Top, gated]).Outcomes(Armor()).ToList();

        outcomes.Select(o => (o.Rule.Keyword, o.Gated, o.Holds)).ShouldBe([("Top", false, true), ("Curtain", true, false)]);
        outcomes[0].Terms.Select(t => t.Value).ShouldBe([1, 0]);
        outcomes[1].Terms.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(0.5, true)]
    public void AKeywordIsLeftUnsaidWhileOneOutrankingItHoldsForTheSameWearer(double front, bool curtain)
    {
        var curtainRule = new CoverageRule("Curtain", MaleFemaleGender.Female, [new CoverageTerm(new CoverageShare("low", Low), AtLeast: 0.5)], Outranked: ["Top"]);
        var recipe = Recipe(new FakeCoverage { [Front] = front, [Back] = 0, [Low] = 1 }, [Top, curtainRule]);

        recipe.Suggest(Armor(), RecipeAsks.Run()).Any(s => s.Trait == "test:Curtain").ShouldBe(curtain);
        recipe.Outcomes(Armor()).Single(o => o.Rule.Keyword == "Curtain").OutrankedBy.ShouldBe(curtain ? null : "Top");
    }

    [Fact]
    public void ReportedTermsAreGivenButNotRequiredAndAKeywordIsSuggestedOnce()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0.25 };
        var left = Top with { Reported = [new CoverageTerm(new CoverageShare("other", Back))] };
        var right = Top with { Reported = [new CoverageTerm(new CoverageShare("other", Front))] };

        var suggestions = Recipe(coverage, [left, right]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Top", "front 100% covered, back 25% covered (also: other 25% covered)", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void AHemIsWhereTheLastStepCoveredFromTheTopSits()
    {
        var hem = new CoverageHem("leg", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.75);
        var rule = new CoverageRule("Skirt", MaleFemaleGender.Female, [new CoverageTerm(hem, 0.4, 0.6)]);

        var suggestions = Recipe(new FakeCoverage { [Front] = 1, [Back] = 0.75, [Low] = 0.25 }, [rule]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Skirt", "leg 50% of the way down covered", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void AGapEndsAHemEvenWithClothBelowIt() =>
        new CoverageHem("leg", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.75).Value(new CoverageReadings(c => FakeCoverage.Result(c, c == Back ? 0 : 1))).ShouldBe(0.25);

    [Fact]
    public void NothingAtTheTopIsAHemOfNothing() =>
        new CoverageHem("leg", [(0.25, Front), (0.5, Back)], Covered: 0.75).Value(new CoverageReadings(c => FakeCoverage.Result(c, 0))).ShouldBe(0);

    [Theory]
    [InlineData(1, 0, 0, 0.75)] // a keyhole under a collar
    [InlineData(1, 1, 0, 0)] // a collar deeper than the lead
    [InlineData(0, 0, 1, 0.5)] // open from the top
    public void AnOpeningUnderALeadOfCoverIsMeasuredFromTheTop(double front, double back, double low, double reach) =>
        new CoverageHem("neckline", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.5, Bare: true, Lead: 1)
            .Value(new CoverageReadings(c => FakeCoverage.Result(c, c == Front ? front : c == Back ? back : low))).ShouldBe(reach);

    [Fact]
    public void ARecordWithNoMeshForTheSexSuggestsNothing() =>
        Recipe(new FakeCoverage(), [Top]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();

    private static CoverageRecipe Recipe(ICoverage coverage, IReadOnlyList<CoverageRule> rules) => new(new RecipeInfo("c", "C"), coverage, rules, id => $"test:{id}");

    private IRecordContext Armor(params string[] keywords)
    {
        var armor = _mod.Armors.AddNew("Armor");
        foreach (var id in keywords)
        {
            armor.Keywords = [.. armor.Keywords ?? [], _mod.Keywords.AddNew(id).ToLink()];
        }
        foreach (var id in Defined.Where(id => !_mod.Keywords.Any(k => k.EditorID == id)))
        {
            _mod.Keywords.AddNew(id);
        }
        return new TestModlist(GameRelease.SkyrimSE, _mod).Context(armor);
    }
}
