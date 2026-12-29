// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using Shouldly;
using static PatchStudio.Core.Tests.BodySlide.BodySlideMods;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>Builds with BodySlide's own code, from a real mesh.</summary>
public sealed class OutfitRunTests : IDisposable
{
    private static readonly string[] Names = ["One", "Crash", "Two", "Three"];

    private readonly BodySlideMods _mods = new();

    public OutfitRunTests()
    {
        _mods.Mesh("Shape/shape.nif", Boots);
        // both move the first vertices up, by 10 and by enough to tell them from the others
        _mods.Sliders("Shape/Height.bsd", Enumerable.Range(0, 5).Select(i => (i, new Vector3(0, 0, 10))));
        _mods.Sliders("Shape/Cut.bsd", Enumerable.Range(0, 30).Select(i => (i, Vector3.One)));
    }

    private string Output => _mods.Tree.Dir("out");

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void EachEndOfTheWeightSliderTakesItsOwnValueOfThePreset()
    {
        _mods.Sets("Mod", "a.osp", RealSet("Boots", "boots", Slider("Height", "Height.bsd")));

        Build(Choice(new("a.osp", "Boots"), new(25, 100))).ShouldBe([null]);

        var before = Vertices(new MemoryStream(Boots));
        Moved("meshes/boots_0.nif", before).ShouldBe(2.5f, 0.01f);
        Moved("meshes/boots_1.nif", before).ShouldBe(10f, 0.01f);
    }

    [Fact]
    public void AZapTheUserSetTakesItsVerticesAwayAndMorphsAreWrittenWithThePathTheGameLooksFor()
    {
        _mods.Sets("Mod", "a.osp", RealSet("Boots", "boots", Slider("Height", "Height.bsd") + Slider("Cut", "Cut.bsd", "zap=\"true\"")));
        var id = new OutfitId("a.osp", "Boots");

        Build(Choice(id, new(0, 0)) with { Morphs = true, Zaps = new Dictionary<string, bool> { ["Cut"] = true } }).ShouldBe([null]);

        Vertices(File.OpenRead(Path.Combine(Output, "meshes/boots_1.nif"))).Count.ShouldBe(Vertices(new MemoryStream(Boots)).Count - 30);
        File.Exists(Path.Combine(Output, "meshes/boots.tri")).ShouldBeTrue();
        File.ReadAllText(Path.Combine(Output, "meshes/boots_1.nif"), System.Text.Encoding.Latin1).ShouldContain("BODYTRI");
    }

    [Fact]
    public void FilesAreFoundWhateverTheirLetterCaseAndOtherModsData()
    {
        _mods.Sliders("Other/Height.bsd", [(0, new Vector3(0, 0, 10))]);
        _mods.Sets("Mod", "a.osp", RealSet("Boots", "boots", Slider("Height", @"..\other\HEIGHT.bsd")).Replace("shape.nif", "SHAPE.NIF", StringComparison.Ordinal));

        Build(Choice(new("a.osp", "Boots"), new(0, 100))).ShouldBe([null]);

        Moved("meshes/boots_1.nif", Vertices(new MemoryStream(Boots))).ShouldBe(10f, 0.01f);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(20, true)]
    // its reader takes the rest for zeros
    [InlineData(200, false)]
    [InlineData(3000, false)]
    [InlineData(20000, false)]
    [InlineData(40000, false)]
    public void ABrokenMeshLeavesTheOthersBuiltAndTheLogNamesEach(int length, bool told)
    {
        _mods.Mesh("Shape/broken.nif", Boots[..length]);
        _mods.Sets("Mod", "a.osp", RealSet("Broken", "broken", "").Replace("shape.nif", "broken.nif", StringComparison.Ordinal) + RealSet("Boots", "boots", ""));

        var log = new ToolLog();

        var reasons = Build(log, Choice(new("a.osp", "Broken"), new(0, 0)), Choice(new("a.osp", "Boots"), new(0, 0)));

        reasons.ShouldBe([told ? "Unable to load input nif: broken.nif" : null, null]);
        log.Lines.ShouldBe([told ? "Failed Broken: Unable to load input nif: broken.nif" : "Built Broken", "Built Boots"], ignoreOrder: true);
    }

    [Fact]
    public void APresetWithANumberThatIsNoneStillBuildsEveryOutfit()
    {
        _mods.File("Mod", "SliderPresets/p.xml", """<SliderPresets><Preset name="P"><SetSlider name="Height" size="small" value="NaN"/><SetSlider name="Height" size="big" value="100"/></Preset></SliderPresets>""");
        _mods.Sets("Mod", "a.osp", RealSet("Boots", "boots", Slider("Height", "Height.bsd")) + RealSet("Other", "other", ""));
        var data = _mods.Read();
        var preset = data.Presets.Single();

        var reasons = new OutfitRun(_mods.Load(), _mods.Tree.Dir("cache"))
            .Build([.. data.Outfits.Select(o => new OutfitBuild("l", o, preset, false, new Dictionary<string, bool>()))], Output, cancel: TestContext.Current.CancellationToken);

        reasons.Select(r => r.Reason).ShouldBe([null, null]);
        Moved("meshes/boots_1.nif", Vertices(new MemoryStream(Boots))).ShouldBe(10f, 0.01f);
    }

    [Fact]
    public void WhenTheHelperCrashesOnlyTheOutfitThatDoesItIsLost()
    {
        var runs = _mods.Tree.Path("runs");
        var helper = Sh.Runnable(_mods.Tree.File("helper", $"""
            #!/bin/sh
            echo x >> "{runs}"
            last=$(($(grep -o '"Name"' "$1" | wc -l) - 1))
            if grep -q '"Name":"Crash"' "$1"; then
              for n in $(seq 0 $((last > 1 ? 1 : last))); do echo "start $n" >> "$2"; done
              exit 139
            fi
            for n in $(seq 0 $last); do printf "start $n\nbuilt $n\n" >> "$2"; done
            """));
        _mods.Sets("Mod", "a.osp", string.Concat(Names.Select(n => RealSet(n, n, ""))));

        var reasons = new OutfitRun(_mods.Load(), _mods.Tree.Dir("cache"), helper)
            .Build(Builds([.. Names.Select(n => Choice(new("a.osp", n), new(0, 0)))]), Output, cancel: TestContext.Current.CancellationToken);

        reasons.Select(r => r.Reason).ShouldBe([null, "", null, null]);
        File.ReadAllLines(runs).Length.ShouldBe(4);
        Directory.EnumerateFileSystemEntries(_mods.Tree.Path("cache/runs")).ShouldBeEmpty();
    }

    private sealed record Chosen(OutfitId Id, SliderValue Value)
    {
        public bool Morphs { get; init; }

        public IReadOnlyDictionary<string, bool> Zaps { get; init; } = new Dictionary<string, bool>();
    }

    private static Chosen Choice(OutfitId id, SliderValue value) => new(id, value);

    private List<OutfitBuild> Builds(Chosen[] chosen)
    {
        var data = _mods.Read();
        return [.. chosen.Select(c => new OutfitBuild(
            "l", data.Find(c.Id)!, new Preset(new("p.xml", "P"), [], new Dictionary<string, SliderValue> { ["Height"] = c.Value }), c.Morphs, c.Zaps))];
    }

    private string?[] Build(params Chosen[] chosen) => Build(null, chosen);

    private string?[] Build(ToolLog? log, params Chosen[] chosen) =>
        [.. new OutfitRun(_mods.Load(), _mods.Tree.Dir("cache")).Build(Builds(chosen), Output, log: log, cancel: TestContext.Current.CancellationToken).Select(r => r.Reason)];

    private float Moved(string path, List<Vector3> before) => Vertices(File.OpenRead(Path.Combine(Output, path)))[0].Z - before[0].Z;
}
