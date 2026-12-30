// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class MeshShapeModelTests
{
    private const string Opaque = "Pelvis.Front.Left.0.Opaque";

    private static readonly MeshShapeCheck PelvisFront = MeshShapeFeatures.Raw.Single(r => r.Name == Opaque).Measure.Checks[0];
    private static readonly MeshShapeCheck Low = new(new BodyPoint(BodyRegion.LeftCalf), new Aim(0), new Cone(20, 4));
    private static readonly MeshShapeRule Curtain = new("Curtain", MaleFemaleGender.Female, [new MeshShapeTerm(new CoverageShare("low", Low), AtLeast: 0.5)]);
    private static readonly MeshShapeRule Top = new("Top", MaleFemaleGender.Female, [new MeshShapeTerm(new CoverageShare("low", Low), AtMost: 0.5)]);

    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);

    [Theory]
    [InlineData(0.4, -2)]
    [InlineData(0.6, 2)]
    [InlineData(0.49999999999, 2)]
    public void ALikelihoodIsTheNetworksMeanAveragedWithTheTreesReadInSinglePrecision(double share, double margin) =>
        Tiny().Likelihoods(new Dictionary<string, double> { [Opaque] = share }, MaleFemaleGender.Female)["Curtain"].ShouldBe(Blend(margin), 1e-9);

    [Fact]
    public void AClothReadingAnArmorLacksReadsAsTheModelsFill() =>
        Tiny().Likelihoods(new Dictionary<string, double>(), MaleFemaleGender.Female)["Curtain"].ShouldBe(Blend(2), 1e-9);

    [Fact]
    public void AnInputIsClampedToTheModelsDeviations() =>
        Tiny(clip: 0.4).Likelihoods(new Dictionary<string, double> { [Opaque] = 0.9 }, MaleFemaleGender.Female)["Curtain"].ShouldBe(Blend(-2), 1e-9);

    [Fact]
    public void TheWearersSexIsAnInputAndEachSexHasItsOwnThreshold()
    {
        var bySex = Tiny(split: 1);

        bySex.Likelihoods(new Dictionary<string, double>(), MaleFemaleGender.Female)["Curtain"].ShouldBe(Blend(-2), 1e-9);
        bySex.Likelihoods(new Dictionary<string, double>(), MaleFemaleGender.Male)["Curtain"].ShouldBe(Blend(2), 1e-9);
        bySex.Threshold("Curtain", MaleFemaleGender.Female).ShouldBe(0.5, 1e-6);
        bySex.Threshold("Curtain", MaleFemaleGender.Male).ShouldBe(0.9, 1e-6);
    }

    [Fact]
    public void AFeatureAnArmorLacksIsMissingForARawReadingAndNoneForAWord()
    {
        MeshShapeFeatures.Absent(Opaque).ShouldBe(double.NaN);
        MeshShapeFeatures.Absent("word:SKIRT").ShouldBe(0);
        MeshShapeFeatures.Absent("slot52").ShouldBe(0);
    }

    [Fact]
    public void TheShippedModelGivesTheLikelihoodsItsTrainerDid()
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Kit", "Data", "mesh-shape-model-fixture.json")));
        var model = MeshShapeModel.Shipped;
        foreach (var armor in fixture.RootElement.EnumerateArray())
        {
            var features = armor.GetProperty("features").EnumerateObject().ToDictionary(f => f.Name, f => f.Value.GetDouble());
            var got = model.Likelihoods(features, armor.GetProperty("male").GetBoolean() ? MaleFemaleGender.Male : MaleFemaleGender.Female);
            foreach (var expected in armor.GetProperty("likelihoods").EnumerateObject())
            {
                got[expected.Name].ShouldBe(expected.Value.GetDouble(), 2e-3, expected.Name);
            }
        }
    }

    [Fact]
    public void TheShippedModelReadsOnlyWhatAnArmorsFeaturesGive()
    {
        var read = MeshShapeFeatures.Raw.Select(r => r.Name).ToHashSet(StringComparer.Ordinal);

        MeshShapeModel.Shipped.Inputs.Where(i => i.Contains('.', StringComparison.Ordinal)).ShouldAllBe(i => read.Contains(i));
    }

    [Fact]
    public void AnArmorsWordsSplitItsNamesWhereCaseTurnsAndAtAnythingNotALetter() =>
        MeshShapeFeatures.Words("aTPDressLewd", "Thorn Princess Dress (Red)").ShouldBe(new HashSet<string> { "TPDRESS", "LEWD", "THORN", "PRINCESS", "DRESS", "RED" }, ignoreOrder: true);

    [Fact]
    public void ALearnedKeywordTakesThePlaceOfItsRulesAndSaysHowLikely()
    {
        var suggestions = Recipe(new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 0 }, [Curtain]).Suggest(Armor(), RecipeAsks.Run()).ToList();

        suggestions.ShouldHaveSingleItem().Trait.ShouldBe("test:Curtain");
        suggestions[0].Reason.ShouldBe("69% likely, based on tagged outfits");
        Recipe(new FakeMeshShape { [PelvisFront] = 0.1, [Low] = 1 }, [Curtain]).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();
    }

    [Fact]
    public void ALearnedKeywordKeepsItsRulesGateAndOutranking()
    {
        var meshShape = new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 0 };

        Recipe(meshShape, [Curtain with { Requires = RecordTest.AnyKeyword("Cape") }]).Outcomes(Armor()).ShouldHaveSingleItem().Gated.ShouldBeTrue();
        Recipe(meshShape, [Top, Curtain with { Outranked = ["Top"] }]).Outcomes(Armor()).Single(o => o.Rule.Keyword == "Curtain").OutrankedBy.ShouldBe("Top");
    }

    [Fact]
    public void AMensKeywordSharesTheWomensHeadUnderTheMensThreshold()
    {
        var mens = Curtain with { Keyword = "Curtain_Male", Sex = MaleFemaleGender.Male };
        var outcomes = Recipe(new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 0 }, [Curtain, mens], new LearnedKeywords(Tiny(), k => k.Replace("_Male", "", StringComparison.Ordinal))).Outcomes(Armor()).ToList();

        outcomes.Single(o => o.Rule.Keyword == "Curtain").Holds.ShouldBeTrue();
        var male = outcomes.Single(o => o.Rule.Keyword == "Curtain_Male");
        male.Terms.ShouldHaveSingleItem().Term.ShouldBe(new MeshShapeTerm(new LearnedLikelihood("Curtain"), AtLeast: 0.9f));
        male.Holds.ShouldBeFalse();
    }

    [Fact]
    public void ATermKeptFromAKeywordsRulesMustHoldBesideTheModel()
    {
        var kept = new LearnedKeywords(Tiny(), k => k, (_, t) => t.Measure.Name == "low");

        Recipe(new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 0 }, [Curtain], kept).Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();
        Recipe(new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 1 }, [Curtain, Curtain], kept).Outcomes(Armor()).ShouldHaveSingleItem().Terms.Count.ShouldBe(2);
    }

    [Fact]
    public void AKeywordTheModelHasNoHeadForKeepsItsRules() =>
        Recipe(new FakeMeshShape { [PelvisFront] = 0.1, [Low] = 0 }, [Top, Top]).Outcomes(Armor()).Select(o => o.Rule).ShouldBe([Top, Top]);

    [Fact]
    public void MeshShapeIsAskedToKeepALikelihoodByWhatItDependsOnAndNoneOfTheClothReadingsBehindIt()
    {
        var asked = new Asked(new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 0 });
        var armor = _mod.Armors.AddNew("LaceBikini");
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };

        new MeshShapeRecipe(new RecipeInfo("c", "C"), asked, [Curtain, Top], id => $"test:{id}", new LearnedKeywords(Tiny(), k => k))
            .Outcomes(new TestModlist(GameRelease.SkyrimSE, _mod).Context(armor)).Count().ShouldBe(2);

        asked.Measures.OfType<CoverageStatistic>().ShouldBeEmpty();
        asked.Measures.OfType<LearnedReading>().ShouldHaveSingleItem().ShouldBe(new LearnedReading("Curtain", Tiny().Id, MaleFemaleGender.Female, "slot32,word:BIKINI,word:LACE"));
        asked.Measures.Count.ShouldBe(2);
    }

    [Fact]
    public void OfKeywordsInOneGroupOnlyTheLikeliestHolds()
    {
        // the curtain is the likelier, the top the further over its lower threshold
        var recipe = Recipe(new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 0 }, [Curtain, Top], new LearnedKeywords(Pair(), k => k) { Group = _ => "piece" });
        var outcomes = recipe.Outcomes(Armor()).ToList();

        recipe.Group("Top").ShouldBe("piece");
        outcomes.Single(o => o.Rule.Keyword == "Curtain").Holds.ShouldBeTrue();
        var top = outcomes.Single(o => o.Rule.Keyword == "Top");
        top.Holds.ShouldBeFalse();
        top.OutrankedBy.ShouldBe("Curtain");
    }

    [Fact]
    public void WithoutTheModelTheRulesDecide() =>
        Recipe(new FakeMeshShape { [PelvisFront] = 0.9, [Low] = 0 }, [Curtain]).Rules().Suggest(Armor(), RecipeAsks.Run()).ShouldBeEmpty();

    // one network rating every keyword even, averaged with the trees' logistic
    private static double Blend(double margin) => (0.5 + (1 / (1 + Math.Exp(-margin)))) / 2;

    // one keyword, one network of zeros, and one tree splitting an input below a half: -2 to the left, 2 to the right
    private static MeshShapeModel Tiny(int split = 0, double clip = 6) =>
        Model("\"Curtain\"", "0.5", "0.9", clip,
        [
            Floats("fill", [0.9f, 0]), Floats("mean", [0, 0]), Floats("scale", [1, 1]),
            Halves("n0.w1", [1, 2]), Floats("n0.b1", [0]), Halves("n0.w2", [1, 1]), Floats("n0.b2", [0]), Halves("n0.w3", [1, 1]), Floats("n0.b3", [0]),
            Floats("tree.base", [0]), ("tree.feature", "int16", [3], Bytes<short>([(short)split, -1, -1])), Floats("tree.cut", [0.5f, -2, 2]),
            Ints("tree.left", [1, -1, -1]), Ints("tree.right", [2, -1, -1]), Ints("tree.start", [0, 3]), Ints("tree.count", [1]),
        ]);

    // Tiny's curtain beside a top whose one tree is a leaf of 0.4, under thresholds of 0.6 and 0.3
    private static MeshShapeModel Pair() =>
        Model("\"Curtain\",\"Top\"", "0.6,0.3", "0.9,0.9", 6,
        [
            Floats("fill", [0.9f, 0]), Floats("mean", [0, 0]), Floats("scale", [1, 1]),
            Halves("n0.w1", [1, 2]), Floats("n0.b1", [0]), Halves("n0.w2", [1, 1]), Floats("n0.b2", [0]), Halves("n0.w3", [2, 1]), Floats("n0.b3", [0, 0]),
            Floats("tree.base", [0, 0]), ("tree.feature", "int16", [4], Bytes<short>([0, -1, -1, -1])), Floats("tree.cut", [0.5f, -2, 2, 0.4f]),
            Ints("tree.left", [1, -1, -1, -1]), Ints("tree.right", [2, -1, -1, -1]), Ints("tree.start", [0, 3, 4]), Ints("tree.count", [1, 1]),
        ]);

    // the trainer's file: a header naming the keywords and thresholds, then the arrays it lists
    private static MeshShapeModel Model(string keywords, string women, string men, double clip, (string Name, string Type, int[] Shape, byte[] Bytes)[] arrays)
    {
        var listed = string.Join(",", arrays.Select(a => $$"""{"name":"{{a.Name}}","type":"{{a.Type}}","shape":[{{string.Join(",", a.Shape)}}]}"""));
        var header = Encoding.UTF8.GetBytes($$"""{"inputs":["{{Opaque}}","sex:male"],"keywords":[{{keywords}}],"women":[{{women}}],"men":[{{men}}],"networks":1,"clip":{{clip.ToString(System.Globalization.CultureInfo.InvariantCulture)}},"arrays":[{{listed}}]}""");
        using var model = new MemoryStream();
        model.Write(Encoding.ASCII.GetBytes("PSCM"));
        model.Write(BitConverter.GetBytes(header.Length));
        model.Write(header);
        foreach (var array in arrays)
        {
            model.Write(array.Bytes);
        }
        model.Position = 0;
        return MeshShapeModel.Read(model);
    }

    private static (string, string, int[], byte[]) Floats(string name, float[] values) => (name, "float32", [values.Length], Bytes<float>(values));

    private static (string, string, int[], byte[]) Ints(string name, int[] values) => (name, "int32", [values.Length], Bytes<int>(values));

    private static (string, string, int[], byte[]) Halves(string name, int[] shape) => (name, "float16", shape, new byte[shape.Aggregate(2, (a, b) => a * b)]);

    private static byte[] Bytes<T>(T[] values)
        where T : struct => System.Runtime.InteropServices.MemoryMarshal.AsBytes<T>(values).ToArray();

    private static MeshShapeRecipe Recipe(FakeMeshShape meshShape, IReadOnlyList<MeshShapeRule> rules, LearnedKeywords? learned = null) =>
        new(new RecipeInfo("c", "C"), meshShape, rules, id => $"test:{id}", learned ?? new LearnedKeywords(Tiny(), k => k));

    private IRecordContext Armor() => new TestModlist(GameRelease.SkyrimSE, _mod).Context(_mod.Armors.AddNew("Item"));

    // mesh shape that notes the measures it is asked to keep values for
    private sealed class Asked(FakeMeshShape inner) : IMeshShape
    {
        public List<object> Measures { get; } = [];

        public IReadOnlyList<MeshShapeResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<MeshShapeCheck> checks) => inner.Check(record, sex, checks);

        public IReadOnlyList<double?>? Measure(
            IRecordContext record, MaleFemaleGender sex, IReadOnlyList<MeshShapeCheck> checks, IReadOnlyList<object> measures, Func<IReadOnlyList<MeshShapeResult>, IReadOnlyList<double?>> values)
        {
            Measures.AddRange(measures);
            return Check(record, sex, checks) is { } results ? values(results) : null;
        }
    }
}
