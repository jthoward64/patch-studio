// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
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
        var suggestions = Recipe(new FakeCoverage { [Front] = 1, [Back] = 0.25 }, [Top]).Suggest(Armor(), new HashSet<string>()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Top", "front 100% covered, back 25% covered", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void ATermOutOfBoundsSuggestsNothing() =>
        Recipe(new FakeCoverage { [Front] = 0.5, [Back] = 0 }, [Top]).Suggest(Armor(), new HashSet<string>()).ShouldBeEmpty();

    [Fact]
    public void KeywordsAlreadyThereDismissedOrNotLoadedAreNotSuggested()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0 };

        Recipe(coverage, [Top]).Suggest(Armor("Top"), new HashSet<string>()).ShouldBeEmpty();
        Recipe(coverage, [Top]).Suggest(Armor(), new HashSet<string> { "test:Top" }).ShouldBeEmpty();
        new CoverageRecipe(new RecipeInfo("c", "C"), coverage, [Top], _ => null).Suggest(Armor(), new HashSet<string>()).ShouldBeEmpty();
    }

    [Fact]
    public void ARuleThatRequiresAKeywordWaitsForItAndSaysItHasIt()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0 };
        var rule = Top with { Requires = RecordTest.AnyKeyword("Curtain", "Cape") };

        Recipe(coverage, [rule]).Suggest(Armor(), new HashSet<string>()).ShouldBeEmpty();
        Recipe(coverage, [rule]).Suggest(Armor("Curtain"), new HashSet<string>()).ShouldHaveSingleItem().Reason.ShouldBe("Curtain or Cape, front 100% covered, back 0% covered");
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

    [Fact]
    public void ReportedTermsAreGivenButNotRequiredAndAKeywordIsSuggestedOnce()
    {
        var coverage = new FakeCoverage { [Front] = 1, [Back] = 0.25 };
        var left = Top with { Reported = [new CoverageTerm(new CoverageShare("other", Back))] };
        var right = Top with { Reported = [new CoverageTerm(new CoverageShare("other", Front))] };

        var suggestions = Recipe(coverage, [left, right]).Suggest(Armor(), new HashSet<string>()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Top", "front 100% covered, back 25% covered (also: other 25% covered)", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void AHemIsWhereTheLastStepCoveredFromTheTopSits()
    {
        var hem = new CoverageHem("leg", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.75);
        var rule = new CoverageRule("Skirt", MaleFemaleGender.Female, [new CoverageTerm(hem, 0.4, 0.6)]);

        var suggestions = Recipe(new FakeCoverage { [Front] = 1, [Back] = 0.75, [Low] = 0.25 }, [rule]).Suggest(Armor(), new HashSet<string>()).ToList();

        suggestions.ShouldBe([new Suggestion("test:Skirt", "leg 50% of the way down covered", MaleFemaleGender.Female)]);
    }

    [Fact]
    public void AGapEndsAHemEvenWithClothBelowIt() =>
        new CoverageHem("leg", [(0.25, Front), (0.5, Back), (0.75, Low)], Covered: 0.75).Value(new CoverageReadings(c => Result(c, c == Back ? 0 : 1))).ShouldBe(0.25);

    [Fact]
    public void NothingAtTheTopIsAHemOfNothing() =>
        new CoverageHem("leg", [(0.25, Front), (0.5, Back)], Covered: 0.75).Value(new CoverageReadings(c => Result(c, 0))).ShouldBe(0);

    [Fact]
    public void ARecordWithNoMeshForTheSexSuggestsNothing() =>
        Recipe(new FakeCoverage(), [Top]).Suggest(Armor(), new HashSet<string>()).ShouldBeEmpty();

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

    // a check's share of blocked rays, made from that many of four rays hitting
    private static CoverageResult Result(CoverageCheck check, double share) => new(check, [.. Enumerable.Range(0, 4).Select(i => Hit(i < share * 4))]);

    private static RayHit Hit(bool blocked) =>
        new(new CoverageRay(Vector3.Zero, Vector3.UnitY, 0, 1), blocked ? 0.5f : null, blocked ? "Cloth" : null, blocked ? new HitAlpha(false, false, 0, null) : null);

    private sealed class FakeCoverage : Dictionary<CoverageCheck, double>, ICoverage
    {
        public IReadOnlyList<CoverageResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks) =>
            Count == 0 ? null : [.. checks.Select(c => Result(c, this[c]))];
    }
}
