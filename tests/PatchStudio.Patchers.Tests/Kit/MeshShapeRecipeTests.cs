// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class MeshShapeRecipeTests
{
    private static readonly MeshShapeCheck Front = new(new BodyPoint(BodyRegion.Chest), new Aim(0), new Cone(20, 4));
    private static readonly MeshShapeCheck Back = new(new BodyPoint(BodyRegion.Chest), new Aim(180), new Cone(20, 4));
    private static readonly MeshShapeCheck Low = new(new BodyPoint(BodyRegion.LeftCalf), new Aim(0), new Cone(20, 4));
    private static readonly MeshShapeRule Top = new("Top", MaleFemaleGender.Female, [new MeshShapeTerm(new CoverageShare("front", Front), AtLeast: 0.75), new MeshShapeTerm(new CoverageShare("back", Back), AtMost: 0.25)]);

    private static readonly string[] Defined = ["Top", "Curtain"];

    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void SuggestsAKeywordWhenEveryTermHoldsAndSaysWhy()
    {
        var suggestions = Recipe(new FakeMeshShape { [Front] = 1, [Back] = 0.25 }, [Top]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Top", "front 100% covered, back 25% covered", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void ATermOutOfBoundsSuggestsNothing() =>
        Recipe(new FakeMeshShape { [Front] = 0.5, [Back] = 0 }, [Top]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();

    [Fact]
    public void SuggestsAndMeasuresNothingUnlessRun()
    {
        var meshShape = new FakeMeshShape { [Front] = 1, [Back] = 0 };

        Recipe(meshShape, [Top]).Suggest(Armor(), RecipeAsks.Shown()).ShouldBeEmpty();
        meshShape.Measured.ShouldBeEmpty();
    }

    [Fact]
    public void MeasuresOnlyTheMeshesOfTheSexAsked()
    {
        var meshShape = new FakeMeshShape { [Front] = 1, [Back] = 0 };
        var men = Top with { Keyword = "Curtain", Sex = MaleFemaleGender.Male };

        Recipe(meshShape, [Top, men]).Suggest(Armor(), RecipeAsks.Run() with { Sex = MaleFemaleGender.Male }).ShouldHaveSingleItem().Trait.ShouldBe("test:Curtain");
        meshShape.Measured.Distinct().ShouldBe([MaleFemaleGender.Male]);
    }

    [Fact]
    public void DeclaresTheTraitOfEveryRuleWithALoadedKeyword() =>
        new MeshShapeRecipe(new RecipeInfo("c", "C"), new FakeMeshShape(), [Top, Top with { Keyword = "Curtain" }], id => id == "Top" ? "test:Top" : null)
            .Traits.ShouldBe(new HashSet<string> { "test:Top" });

    [Fact]
    public void DismissedOrNotLoadedKeywordsAreNotSuggested()
    {
        var meshShape = new FakeMeshShape { [Front] = 1, [Back] = 0 };

        Recipe(meshShape, [Top]).Suggest(Armor(), RecipeAsks.Run("test:Top")).ShouldBeEmpty();
        new MeshShapeRecipe(new RecipeInfo("c", "C"), meshShape, [Top], _ => null).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();
    }

    [Fact]
    public void ARuleThatRequiresAKeywordWaitsForItAndSaysItHasIt()
    {
        var meshShape = new FakeMeshShape { [Front] = 1, [Back] = 0 };
        var rule = Top with { Requires = RecordTest.AnyKeyword("Curtain", "Cape") };

        Recipe(meshShape, [rule]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();
        Recipe(meshShape, [rule]).Suggest(Armor("Curtain"), RecipeAsks.Run()).ShouldHaveSingleItem().Reason.ShouldBe("Curtain or Cape, front 100% covered, back 0% covered");
    }

    [Fact]
    public void OutcomesWeighEveryRuleAndLeaveAGatedOneUnmeasured()
    {
        var gated = Top with { Keyword = "Curtain", Requires = RecordTest.AnyKeyword("Cape") };

        var outcomes = Recipe(new FakeMeshShape { [Front] = 1, [Back] = 0 }, [Top, gated]).Outcomes(Armor()).ToList();

        outcomes.Select(o => (o.Rule.Keyword, o.Gated, o.Holds)).ShouldBe([("Top", false, true), ("Curtain", true, false)]);
        outcomes[0].Terms.Select(t => t.Value).ShouldBe([1, 0]);
        outcomes[1].Terms.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(0.5, true)]
    public void AKeywordIsLeftUnsaidWhileOneOutrankingItHoldsForTheSameWearer(double front, bool curtain)
    {
        var curtainRule = new MeshShapeRule("Curtain", MaleFemaleGender.Female, [new MeshShapeTerm(new CoverageShare("low", Low), AtLeast: 0.5)], Outranked: ["Top"]);
        var recipe = Recipe(new FakeMeshShape { [Front] = front, [Back] = 0, [Low] = 1 }, [Top, curtainRule]);

        recipe.Suggest(Armor(), RecipeAsks.Run()).Any(s => s.Trait == "test:Curtain").ShouldBe(curtain);
        recipe.Outcomes(Armor()).Single(o => o.Rule.Keyword == "Curtain").OutrankedBy.ShouldBe(curtain ? null : "Top");
    }

    [Fact]
    public void ReportedTermsAreGivenButNotRequiredAndAKeywordIsSuggestedOnce()
    {
        var meshShape = new FakeMeshShape { [Front] = 1, [Back] = 0.25 };
        var left = Top with { Reported = [new MeshShapeTerm(new CoverageShare("other", Back))] };
        var right = Top with { Reported = [new MeshShapeTerm(new CoverageShare("other", Front))] };

        var suggestions = Recipe(meshShape, [left, right]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Top", "front 100% covered, back 25% covered (also: other 25% covered)", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void AHemIsWhereTheLastStepCoveredFromTheTopSits()
    {
        var hem = new CoverageHem("leg", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.75);
        var rule = new MeshShapeRule("Skirt", MaleFemaleGender.Female, [new MeshShapeTerm(hem, 0.4, 0.6)]);

        var suggestions = Recipe(new FakeMeshShape { [Front] = 1, [Back] = 0.75, [Low] = 0.25 }, [rule]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Skirt", "leg covered 50% of the way down", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void AGapEndsAHemEvenWithClothBelowIt() =>
        new CoverageHem("leg", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.75).Value(new MeshShapeReadings(c => FakeMeshShape.Result(c, c == Back ? 0 : 1))).ShouldBe(0.25);

    [Fact]
    public void NothingAtTheTopIsAHemOfNothing() =>
        new CoverageHem("leg", [(0.25, Front), (0.5, Back)], Covered: 0.75).Value(new MeshShapeReadings(c => FakeMeshShape.Result(c, 0))).ShouldBe(0);

    [Theory]
    [InlineData(1, 0, 0, 0.75)] // a keyhole under a collar
    [InlineData(1, 1, 0, 0)] // a collar deeper than the lead
    [InlineData(0, 0, 1, 0.5)] // open from the top
    public void AnOpeningUnderALeadOfCoverIsMeasuredFromTheTop(double front, double back, double low, double reach) =>
        new CoverageHem("neckline", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.5, Bare: true, Lead: 1)
            .Value(new MeshShapeReadings(c => FakeMeshShape.Result(c, c == Front ? front : c == Back ? back : low))).ShouldBe(reach);

    [Fact]
    public void ARecordWithNoMeshForTheSexSuggestsNothing() =>
        Recipe(new FakeMeshShape(), [Top]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();

    private static MeshShapeRecipe Recipe(IMeshShape meshShape, IReadOnlyList<MeshShapeRule> rules) => new(new RecipeInfo("c", "C"), meshShape, rules, id => $"test:{id}");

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
