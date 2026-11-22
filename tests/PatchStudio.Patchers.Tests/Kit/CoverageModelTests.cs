// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class CoverageModelTests
{
    private static readonly CoverageCheck PelvisFront = CoverageFeatures.Raw.Single(r => r.Name == "Pelvis.Front.Left.0.Opaque").Measure.Checks[0];
    private static readonly CoverageCheck Low = new(new BodyPoint(BodyRegion.LeftCalf), new Aim(0), new Cone(20, 4));
    private static readonly CoverageRule Curtain = new("Curtain", MaleFemaleGender.Female, [new CoverageTerm(new CoverageShare("low", Low), AtLeast: 0.5)]);
    private static readonly CoverageRule Top = new("Top", MaleFemaleGender.Female, [new CoverageTerm(new CoverageShare("low", Low), AtMost: 0.5)]);

    // one tree on the pelvis front's opaque share: below a half -2, else 2, missing to the right
    private const string OneSplit = """{"features":["Pelvis.Front.Left.0.Opaque"],"keywords":{"Curtain":{"threshold":0.5,"base":0,"trees":[{"f":[0,0,0],"c":[0.5,-2,2],"l":[1,-1,-1],"r":[2,-1,-1],"m":[0,0,0]}]}}}""";

    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);

    [Theory]
    [InlineData(0.4, -2)]
    [InlineData(0.6, 2)]
    [InlineData(0.49999999999, 2)]
    [InlineData(double.NaN, 2)]
    public void ATreeSplitsInSinglePrecisionAndSendsMissingValuesTheWayItLearned(double share, double margin) =>
        Model(OneSplit).Likelihood("Curtain", [share]).ShouldBe(1 / (1 + Math.Exp(-margin)), 1e-9);

    [Fact]
    public void AFeatureAnArmorLacksIsMissingForARawReadingAndNoneForAWord()
    {
        CoverageFeatures.Absent("Pelvis.Front.Left.0.Opaque").ShouldBe(double.NaN);
        CoverageFeatures.Absent("word:SKIRT").ShouldBe(0);
        CoverageFeatures.Absent("slot52").ShouldBe(0);
    }

    [Fact]
    public void TheExportedTreesGiveTheLikelihoodsTheirTrainerDid()
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Kit", "Data", "learned-fixture.json")));
        var keyword = fixture.RootElement.GetProperty("keyword").GetString()!;
        var model = Model(fixture.RootElement.GetProperty("model").GetRawText());
        foreach (var armor in fixture.RootElement.GetProperty("armors").EnumerateArray())
        {
            var features = armor.GetProperty("features").EnumerateObject().ToDictionary(f => f.Name, f => f.Value.GetDouble());
            // as the trainer read them: a cloth reading the armor lacks missing, anything else 0
            double[] vector = [.. model.Features.Select(f => features.TryGetValue(f, out var v) ? v : f.Contains('.', StringComparison.Ordinal) ? double.NaN : 0)];
            model.Likelihood(keyword, vector).ShouldBe(armor.GetProperty("likelihood").GetDouble(), 1e-6);
        }
    }

    [Fact]
    public void AnArmorsWordsSplitItsNamesWhereCaseTurnsAndAtAnythingNotALetter() =>
        CoverageFeatures.Words("aTPDressLewd", "Thorn Princess Dress (Red)").ShouldBe(new HashSet<string> { "TPDRESS", "LEWD", "THORN", "PRINCESS", "DRESS", "RED" }, ignoreOrder: true);

    [Fact]
    public void ALearnedKeywordTakesThePlaceOfItsRulesAndSaysHowLikely()
    {
        var suggestions = Recipe(new FakeCoverage { [PelvisFront] = 0.9, [Low] = 0 }, [Curtain]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldHaveSingleItem().Trait.ShouldBe("test:Curtain");
        suggestions[0].Reason.ShouldBe("learned from tagged outfits: 88% likely");
        Recipe(new FakeCoverage { [PelvisFront] = 0.1, [Low] = 1 }, [Curtain]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();
    }

    [Fact]
    public void ALearnedKeywordKeepsItsRulesGateAndOutranking()
    {
        var coverage = new FakeCoverage { [PelvisFront] = 0.9, [Low] = 0 };

        Recipe(coverage, [Curtain with { Requires = RecordTest.AnyKeyword("Cape") }]).Outcomes(Armor()).ShouldHaveSingleItem().Gated.ShouldBeTrue();
        Recipe(coverage, [Top, Curtain with { Outranked = ["Top"] }]).Outcomes(Armor()).Single(o => o.Rule.Keyword == "Curtain").OutrankedBy.ShouldBe("Top");
    }

    [Fact]
    public void WithoutTheModelTheRulesDecide() =>
        Recipe(new FakeCoverage { [PelvisFront] = 0.9, [Low] = 0 }, [Curtain]).Rules().Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();

    private static CoverageModel Model(string json) => CoverageModel.Read(new MemoryStream(Encoding.UTF8.GetBytes(json)));

    private static CoverageRecipe Recipe(FakeCoverage coverage, IReadOnlyList<CoverageRule> rules) =>
        new(new RecipeInfo("c", "C"), coverage, rules, id => $"test:{id}", Model(OneSplit));

    private IRecordContext Armor() => new TestModlist(GameRelease.SkyrimSE, _mod).Context(_mod.Armors.AddNew("Item"));
}
