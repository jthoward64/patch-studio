// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>Builds real meshes into the mod, each told by how far its first vertex moved.</summary>
public sealed class OutfitBuilderTests : IDisposable
{
    private static readonly OutfitId Dress = new("a.osp", "Dress");
    private static readonly OutfitId DressMen = new("b.osp", "Dress");
    private static readonly OutfitId Boots = new("a.osp", "Boots, & more; 'x'");
    private readonly BodySlideMods _mods = new();

    public OutfitBuilderTests()
    {
        _mods.Mesh("Shape/shape.nif", BodySlideMods.Boots);
        Waist(10);
        _mods.Sliders("Shape/Belt.bsd", Enumerable.Range(0, 30).Select(v => (v, Vector3.One)));
        Sets();
        _mods.File("Mod", "SliderPresets/Slim.xml", """<SliderPresets><Preset name="Slim"><SetSlider name="Waist" size="big" value="40"/></Preset></SliderPresets>""");
        _mods.File("Mod", "SliderPresets/Curvy.xml", """<SliderPresets><Preset name="Curvy"><SetSlider name="Waist" size="both" value="90"/></Preset></SliderPresets>""");
    }

    private string Mod => _mods.Tree.Path("out");

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void OnlyWhatChangedIsBuiltAndWhatNoLayerAsksForIsTakenOut()
    {
        var session = Open(Choices("Slim", Dress, Boots));

        Build(session).ShouldBe((2, 0));
        ShouldBeMoved("dress_0.nif", 0);
        ShouldBeMoved("dress_1.nif", 4);
        Files().ShouldBe(["boots_0.nif", "boots_1.nif", "dress_0.nif", "dress_1.nif"]);
        Build(session).ShouldBe((0, 0));

        Choose(session, Custom(new() { Preset = new("Slim.xml", "Slim"), Zaps = new Dictionary<string, bool> { ["Belt"] = true } }, new() { Preset = new("Slim.xml", "Slim") }));
        Build(session).ShouldBe((1, 0));
        Vertices("dress_0.nif").Count.ShouldBe(Vertices("boots_0.nif").Count - 30);

        Choose(session, Choices("Curvy", Dress) with { Morphs = true });
        Build(session).ShouldBe((1, 1));
        Files().ShouldBe(["dress.tri", "dress_0.nif", "dress_1.nif"]);
        ShouldBeMoved("dress_0.nif", 9);
        ShouldBeMoved("dress_1.nif", 9);

        session.Undo();
        Build(session).ShouldBe((2, 0));
        Files().ShouldBe(["boots_0.nif", "boots_1.nif", "dress_0.nif", "dress_1.nif"]);
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void BuildingEveryOutfitLeavesWhatOtherLayersHaveBuilt()
    {
        var session = Open(Choices("Slim", Dress));
        session.Edit(p => p with { Layers = [.. p.Layers, new RulesLayer("m", "Moves", EspWriter.Id) { Settings = BehaviorPatching.Default }], Stack = [.. p.Stack, new LayerItem("m")] });
        _mods.Tree.File("made/meshes/moves.hkx", "moves");
        var part = BuiltPart.Of("1", _mods.Tree.Path("made"), ["meshes/moves.hkx"]) with { Layer = "m" };
        new BuiltMod(Mod).Place(session.Project.Id, _mods.Tree.Path("made"), new Dictionary<string, BuiltPart?> { [BuiltPart.KeyOf("m")] = part }).ShouldBeEmpty();

        Build(session).ShouldBe((1, 0));

        File.ReadAllText(Path.Combine(Mod, "meshes/moves.hkx")).ShouldBe("moves");
    }

    [Fact]
    public void ASliderTheUserSetIsBuiltAndOnlyThatOutfitAgainAndThePreviewIsTheSame()
    {
        OutfitSettings slim = new() { Preset = new("Slim.xml", "Slim") };
        var session = Open(Custom(slim, slim));
        Build(session).ShouldBe((2, 0));

        var moved = Custom(slim with { Sliders = new Dictionary<string, SliderValue> { ["Waist"] = new(20, null) } }, slim);
        Choose(session, moved);
        Build(session).ShouldBe((1, 0));
        ShouldBeMoved("dress_0.nif", 2);
        ShouldBeMoved("dress_1.nif", 4);
        ShouldBeMoved("boots_0.nif", 0);

        var data = session.Records.Data;
        var projects = BodySlideData.Of(data);
        using var looking = new OutfitPreview(() => _mods.Tree.Path("cache"));
        // the second time in the helper that built the first
        for (var i = 0; i < 2; i++)
        {
            var preview = looking.Build(data, BuildPlan.BuildOf(projects, "b", moved, projects.Find(Dress)!)!);
            preview.Keys.ShouldBe(["meshes/dress_0.nif", "meshes/dress_1.nif"], ignoreOrder: true);
            preview.ShouldAllBe(m => m.Value.SequenceEqual(File.ReadAllBytes(Path.Combine(Mod, m.Key))));
        }
        Directory.EnumerateFileSystemEntries(_mods.Tree.Path("cache/previews")).ShouldBeEmpty();
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void OneLayerCanBeBuiltWithoutTheOthers()
    {
        var session = Open(Choices("Slim", Dress));
        session.Edit(p => p with { Layers = [.. p.Layers, new RulesLayer("c", "Custom", EspWriter.Id) { Settings = new OutfitChoices { Custom = new Dictionary<OutfitId, OutfitSettings> { [Boots] = new() } } }], Stack = [.. p.Stack, new LayerItem("c")] });
        var builder = Builder(session);

        builder.Build(builder.Status(Mod, "c"), Mod, cancel: TestContext.Current.CancellationToken).Built.ShouldBe(1);
        Files().ShouldBe(["boots_0.nif", "boots_1.nif"]);
        ShouldBeMoved("boots_1.nif", 0);
        session.Edit(p => LayerOperations.Choose(p, "c", OutfitChoices.NoneCustom));

        builder.Build(builder.Status(Mod, "b"), Mod, cancel: TestContext.Current.CancellationToken).ShouldSatisfyAllConditions(o => o.Built.ShouldBe(1), o => o.Removed.ShouldBe(0));
        builder.Build(builder.Status(Mod, "c"), Mod, cancel: TestContext.Current.CancellationToken).Removed.ShouldBe(1);
        Files().ShouldBe(["dress_0.nif", "dress_1.nif"]);
    }

    [Fact]
    public void OutfitsOfOneNameInTwoFilesAreEachBuiltAsTheirOwn()
    {

        Build(Open(Choices("Slim", Dress, DressMen))).ShouldBe((2, 0));

        Files().ShouldBe(["dress_0.nif", "dress_1.nif", "men_0.nif", "men_1.nif"]);
    }

    [Fact]
    public void OutfitsThatSpellAFolderDifferentlyAreBuiltIntoOne()
    {
        _mods.Sets("Mod", "c.osp", BodySlideMods.RealSet("Upper", "Upper", "").Replace("meshes", "Meshes", StringComparison.Ordinal));
        var session = Open(Choices("Slim", Dress, new("c.osp", "Upper")));

        Build(session).ShouldBe((2, 0));

        Files().ShouldBe(["Upper_0.nif", "Upper_1.nif", "dress_0.nif", "dress_1.nif"]);
        Directory.GetDirectories(Mod).ShouldHaveSingleItem();
        Build(session).ShouldBe((0, 0));
    }

    [Fact]
    public void AChangedSourceIsBuiltAgainAndAnOutfitThatCannotBeBuiltNowKeepsItsLastFiles()
    {
        Build(Open(Choices("Slim", Dress)));
        Waist(20);

        Build(Open(Choices("Slim", Dress))).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 8);

        var status = Builder(Open(Choices("Gone", Dress))).Status(Mod);
        (status.Todo.Count, status.Gone.Count, status.Plan.Problems.Count).ShouldBe((0, 0, 1));
    }

    [Fact]
    public void AnOutfitThatFailsKeepsItsLastFilesAndCountsAsFailedUntilItIsBuilt()
    {
        var session = Open(Choices("Slim", Dress, Boots));
        Build(session).ShouldBe((2, 0));
        string? Failed() => new BuiltMod(Mod).Parts.GetValueOrDefault("meshes/boots")?.Failed;
        _mods.Mesh("Shape/bad.nif", [1, 2, 3]);
        Sets(boots: "bad.nif");
        session = Open(Choices("Slim", Dress, Boots));

        Builder(session).Build(Builder(session).Status(Mod), Mod, cancel: TestContext.Current.CancellationToken).Failed.ShouldHaveSingleItem();

        Files().ShouldBe(["boots_0.nif", "boots_1.nif", "dress_0.nif", "dress_1.nif"]);
        Failed().ShouldBe(Builder(session).Status(Mod).Todo.ShouldHaveSingleItem().Recipe);
        Sets();
        Build(Open(Choices("Slim", Dress, Boots))).ShouldBe((0, 0));
        _mods.Mesh("Shape/bad.nif", BodySlideMods.Boots);
        Sets(boots: "bad.nif");
        Build(Open(Choices("Slim", Dress, Boots))).ShouldBe((1, 0));
        Failed().ShouldBeNull();
    }

    [Fact]
    public void AFailedOutfitIsNamedAndTheOthersAreKept()
    {
        _mods.Mesh("Shape/bad.nif", [1, 2, 3]);
        Sets(boots: "bad.nif");
        var session = Open(Choices("Slim", Dress, Boots));
        var builder = Builder(session);

        var outcome = builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken);

        (outcome.Failed.ShouldHaveSingleItem().Build.Outfit.Id, outcome.Failed[0].Reason, outcome.Built).ShouldBe((Boots, "Unable to load input nif: bad.nif", 1));
        Files().ShouldBe(["dress_0.nif", "dress_1.nif"]);
        builder.Status(Mod).Todo.ShouldHaveSingleItem().Build.Outfit.Id.ShouldBe(Boots);
        builder.Status(Mod).Gone.ShouldBeEmpty();
        Choose(session, Choices("Slim", Dress));
        builder.Status(Mod).Gone.ShouldBeEmpty();
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void AZapTurnsOnTheSlidersItTogglesWhateverTheirNamesAreWrittenIn()
    {
        _mods.Sliders("Shape/Hem.bsd", Enumerable.Range(100, 30).Select(v => (v, Vector3.One)));
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", BodySlideMods.Slider("Größe", "Waist.bsd") + BodySlideMods.Slider("胸", "Waist.bsd")
            + BodySlideMods.Slider("Hem", "Hem.bsd", "zap=\"true\" zaptoggles=\"Größe;胸\"")));
        static OutfitChoices With(bool hem) => new() { Custom = new Dictionary<OutfitId, OutfitSettings> { [Dress] = new() { Zaps = new Dictionary<string, bool> { ["Hem"] = hem } } } };

        var session = Open(With(false));
        Build(session).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 0);

        Choose(session, With(true));
        Build(session).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 20);
    }

    [Fact]
    public void ATickedToggleTakesItsValueAndHoldsSlidersAndZapsOverThePresetAndTheUsersChoice()
    {
        _mods.Sliders("Shape/Hem.bsd", Enumerable.Range(100, 30).Select(v => (v, Vector3.One)));
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", BodySlideMods.Slider("Waist", "Waist.bsd") + BodySlideMods.Slider("Hem", "Hem.bsd", "zap=\"true\"")
            + BodySlideMods.Slider("Fit", "Waist.bsd", "toggle=\"true\" togglevalue=\"50\"")
                .Replace("</Slider>", """<Sets slider="Waist" value="30"/><Sets slider="Hem" value="100"/></Slider>""", StringComparison.Ordinal)));
        static OutfitChoices With(float fit) => new()
        {
            Custom = new Dictionary<OutfitId, OutfitSettings>
            {
                [Dress] = new()
                {
                    Preset = new("Slim.xml", "Slim"),
                    Sliders = new Dictionary<string, SliderValue> { ["Fit"] = new(0, fit) },
                    Zaps = new Dictionary<string, bool> { ["Hem"] = false },
                },
            },
        };

        var session = Open(With(0));
        Build(session).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 4);
        var whole = Vertices("dress_1.nif").Count;

        Choose(session, With(100));
        Build(session).ShouldBe((1, 0));
        ShouldBeMoved("dress_0.nif", 0);
        ShouldBeMoved("dress_1.nif", 8);
        Vertices("dress_1.nif").Count.ShouldBe(whole - 30);
        Vertices("dress_0.nif").Count.ShouldBe(whole - 30);
    }

    [Fact]
    public void AnOutfitTakesTheSlidersOfItsBaseProjectInAnotherModEvenRenamedAndIsBuiltAgainWhenThatChanges()
    {
        const string Mods = "+Base\n+Mod\n";
        _mods.Mesh("Variant/shape.nif", BodySlideMods.Boots);
        _mods.Sets("Mod", "a.osp", Moved(BodySlideMods.RealSet("Dress", "dress", """<BaseProject ProjectFile="SliderSets\old.osp" ProjectName="Old Body" ProjectID="body-1"/>"""), "Variant"));
        void Body(float by, string other)
        {
            _mods.Sliders("Shape/Hips.bsd", [(0, new Vector3(0, 0, by))], "Base");
            _mods.Sets("Base", "body.osp", BodySlideMods.RealSet("New Body", "body", BodySlideMods.Slider("Hips", "Hips.bsd")).Replace("<SliderSet ", "<SliderSet id=\"body-1\" ", StringComparison.Ordinal) + other);
        }
        Body(10, "");

        Build(Open(With("Hips", 50), Mods)).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 5);

        Body(20, "");
        Build(Open(With("Hips", 50), Mods)).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 10);

        Body(20, BodySlideMods.RealSet("Unrelated", "unrelated", ""));
        File.SetLastWriteTimeUtc(_mods.Load(Mods).LoosePath($"{BodySlideMods.Tool}/ShapeData/Shape/Hips.bsd")!, DateTime.UnixEpoch);
        Build(Open(With("Hips", 50), Mods)).ShouldBe((1, 0));
        _mods.Sets("Base", "beside.osp", BodySlideMods.RealSet("Unrelated", "unrelated", ""));
        Build(Open(With("Hips", 50), Mods)).ShouldBe((0, 0));
    }

    [Fact]
    public void AnAddOnInAnotherModAddsItsSlidersToTheOutfitAndItsVariantsForAsLongAsItIsInstalled()
    {
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", BodySlideMods.Slider("Waist", "Waist.bsd")));
        _mods.Sets("Mod", "b.osp", BodySlideMods.RealSet("Dress Two", "two", """<BaseProject ProjectName="Dress"/>"""));
        _mods.Sliders("Shape/Hips.bsd", [(0, new Vector3(0, 0, 10))], "Extra");
        _mods.Sets("Extra", "extra.osp", BodySlideMods.AddOn("Extra", "dress", "Dress", BodySlideMods.Slider("Hips", "Hips.bsd")));
        var two = With("Hips", 50) is { } one ? one with { Custom = one.Custom!.Append(new(new("b.osp", "Dress Two"), one.Custom![Dress])).ToDictionary() } : null!;

        Build(Open(two, "+Extra\n+Mod\n")).ShouldBe((2, 0));
        ShouldBeMoved("dress_1.nif", 5);
        ShouldBeMoved("two_1.nif", 5);

        Build(Open(two)).ShouldBe((2, 0));
        ShouldBeMoved("dress_1.nif", 0);
        ShouldBeMoved("two_1.nif", 0);
    }

    [Fact]
    public void AnAddOnsSliderForTheBodyAloneMovesTheBodyInAnOutfitMadeOverIt()
    {
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", """<ReferenceInfo ProjectFile="SliderSets\body.osp" ProjectName="Body" ShapeName="SHAPE"/>""" + BodySlideMods.Slider("Waist", "Waist.bsd"))
            .Replace("SHAPE", BodySlideMods.ShapeName, StringComparison.Ordinal));
        _mods.Mesh("Body/shape.nif", BodySlideMods.Boots, "Base");
        _mods.Sets("Base", "body.osp", Moved(BodySlideMods.RealSet("Body", "body", ""), "Body"));
        _mods.Sliders("Body/Bust.bsd", [(0, new Vector3(0, 0, 10))], "Extra");
        _mods.Sliders("Body/Hips.bsd", [(0, new Vector3(0, 0, 100))], "Extra");
        _mods.Sets("Extra", "extra.osp", Moved(BodySlideMods.AddOn("Extra", "body", "Body", BodySlideMods.Slider("Bust", "Bust.bsd", "noautoconform=\"true\"") + BodySlideMods.Slider("Hips", "Hips.bsd")), "Body"));

        Build(Open(With("Bust", 50), "+Extra\n+Base\n+Mod\n")).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 5);
        Build(Open(With("Hips", 50), "+Extra\n+Base\n+Mod\n")).ShouldBe((1, 0));
        ShouldBeMoved("dress_1.nif", 0);
    }

    [Fact]
    public void AHelperThatDoesNotStartStopsTheBuildAndChangesNothing()
    {
        var builder = new OutfitBuilder(Open(Choices("Slim", Dress, Boots)), _mods.Tree.Path("cache"), _mods.Tree.Path("gone"));

        var failed = Should.Throw<BuildFailedException>(() => builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken));

        failed.Failure.ShouldBe(BuildFailure.DidNotStart);
        failed.InnerException.ShouldBeOfType<ToolFailedException>().Failure.ShouldBe(ToolFailure.DidNotStart);
        Directory.Exists(Mod).ShouldBeFalse();
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void AMeshChangedByHandIsNotBuiltOver()
    {
        Build(Open(Choices("Slim", Dress, Boots)));
        File.WriteAllText(Path.Combine(Mod, "meshes/dress_0.nif"), "by hand");
        var session = Open(Choices("Curvy", Dress, Boots));

        Builder(session).Status(Mod).Edited.ShouldHaveSingleItem().Outfit.Id.ShouldBe(Dress);
        Build(session).ShouldBe((1, 0));

        Read("dress_0.nif").ShouldBe("by hand");
        ShouldBeMoved("boots_0.nif", 9);
    }

    [Fact]
    public void AProjectOpenedAgainFindsItsBuiltFilesInTheInstalledMod()
    {
        var session = Open(Choices("Slim", Dress));
        var builder = Builder(session);
        var mods = Path.GetDirectoryName(_mods.Load().Source.Mods.Single().Root)!;
        builder.Build(builder.Status(Path.Combine(mods, "Out")), Path.Combine(mods, "Out"), cancel: TestContext.Current.CancellationToken);

        var again = ProjectSession.Open(TestAmethyst.Profile(_mods.Tree, "+Out\n+Mod\n"), session.Project, _mods.Tree.Path("project"), []);

        again.BuiltFolder.ShouldBe(Path.Combine(mods, "Out"));
        again.FilesBelow().ShouldHaveSingleItem().List.Keys.ShouldBe(["meshes/dress_0.nif", "meshes/dress_1.nif"], ignoreOrder: true);
    }

    [Fact]
    public void BuiltFilesAreTheirLayersFilesForExportsArchivesAndToolsButStayInTheMod()
    {
        var session = Open(Choices("Slim", Dress, Boots));
        Build(session);
        var mesh = Read("dress_0.nif");

        session.FilesBelow().ShouldHaveSingleItem().Open("meshes/dress_0.nif").Unwrap().Dispose();
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        ExportedMods.Listed(Mod).ShouldNotContain("meshes/dress_0.nif");
        Read("dress_0.nif").ShouldBe(mesh);
        Build(session).ShouldBe((0, 0));
        ExportRun.Write(session, ExportFormat.Plugin, new ExportArchive(_mods.Tree.Path("zips/Out.zip"))).Problems.ShouldBeEmpty();
        using (var zip = System.IO.Compression.ZipFile.OpenRead(_mods.Tree.Path("zips/Out.zip")))
        {
            zip.Entries.Select(e => e.FullName).ShouldContain("meshes/dress_0.nif");
        }

        session.Edit(p => LayerOperations.SetEnabled(p, "b", false));
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        Directory.Exists(Path.Combine(Mod, "meshes")).ShouldBeFalse();
        session.BuiltSizes()["b"].Files.ShouldBe(4);

        session.Edit(p => LayerOperations.SetEnabled(p, "b", true));
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        Read("dress_0.nif").ShouldBe(mesh);
        Build(session).ShouldBe((0, 0));

        session.Edit(p => LayerOperations.Delete(p, "b"));
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        session.BuiltSizes().ShouldBeEmpty();
        Directory.Exists(Path.Combine(Mod, "meshes")).ShouldBeFalse();
    }

    [Fact]
    public void BuildingOutfitsPutsWhatALayerSwitchedOffHasBuiltAsideForWhenItIsOnAgain()
    {
        var session = Open(Choices("Slim", Dress));
        session.Edit(p => p with
        {
            Layers = [.. p.Layers, new RulesLayer("c", "Custom", EspWriter.Id) { Settings = new OutfitChoices { Custom = new Dictionary<OutfitId, OutfitSettings> { [Boots] = new() } } }],
            Stack = [.. p.Stack, new LayerItem("c")],
        });
        Build(session).ShouldBe((2, 0));
        session.Edit(p => LayerOperations.SetEnabled(p, "c", false));

        Build(session).ShouldBe((0, 0));
        Files().ShouldBe(["dress_0.nif", "dress_1.nif"]);

        session.Undo();
        session.BringBackBuilt();
        Files().ShouldBe(["boots_0.nif", "boots_1.nif", "dress_0.nif", "dress_1.nif"]);
        Build(session).ShouldBe((0, 0));
    }

    [Fact]
    public void AFileOfALayerAboveWinsOverTheBuiltOneAndGivesItBackOnceItIsGone()
    {
        var session = Open(Choices("Slim", Dress));
        Build(session);
        var over = LayerFolder.In(_mods.Tree.Path("layers"));
        Directory.CreateDirectory(Path.Combine(over.Location, "meshes"));
        var real = Path.Combine(over.Location, "meshes/dress_0.nif");
        File.WriteAllText(real, "from a tool");
        var files = new LayerFiles(new Dictionary<string, LayerFile>(StringComparer.OrdinalIgnoreCase) { ["meshes/dress_0.nif"] = LayerFile.Of(real) }, over);
        session.Edit(p => p with { Layers = [.. p.Layers, new RulesLayer("t", "Tool", EspWriter.Id) { Files = files }], Stack = [.. p.Stack, new LayerItem("t")] });

        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        Read("dress_0.nif").ShouldBe("from a tool");
        ShouldBeMoved("dress_1.nif", 4);
        Build(session).ShouldBe((0, 0));
        Read("dress_0.nif").ShouldBe("from a tool");

        session.Undo();
        Build(session).ShouldBe((1, 0));
        ShouldBeMoved("dress_0.nif", 0);
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        ShouldBeMoved("dress_0.nif", 0);
    }

    private static OutfitChoices Choices(string preset, params OutfitId[] outfits) => new() { Preset = new($"{preset}.xml", preset), Outfits = outfits.ToHashSet() };

    private static OutfitChoices With(string slider, float value) =>
        new() { Custom = new Dictionary<OutfitId, OutfitSettings> { [Dress] = new() { Sliders = new Dictionary<string, SliderValue> { [slider] = new(0, value) } } } };

    private static string Moved(string set, string folder) => set.Replace("<DataFolder>Shape<", $"<DataFolder>{folder}<", StringComparison.Ordinal);

    private static OutfitChoices Custom(OutfitSettings dress, OutfitSettings boots) => new() { Custom = new Dictionary<OutfitId, OutfitSettings> { [Dress] = dress, [Boots] = boots } };

    private static void Choose(ProjectSession session, OutfitChoices choices) => session.Edit(p => LayerOperations.Choose(p, "b", choices));

    private ProjectSession Open(OutfitChoices choices, string mods = "+Mod\n") =>
        new(_mods.Load(mods), new Project("P", null, [new RulesLayer("b", "Bodies", EspWriter.Id) { Settings = choices }], [new LayerItem("b")]), _mods.Tree.Path("project"), []);

    private OutfitBuilder Builder(ProjectSession session) => new(session, _mods.Tree.Path("cache"));

    private (int Built, int Removed) Build(ProjectSession session)
    {
        var builder = Builder(session);
        var outcome = builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken);
        outcome.Failed.ShouldBeEmpty();
        outcome.Kept.ShouldBeEmpty();
        return (outcome.Built, outcome.Removed);
    }

    private void Waist(float by) => _mods.Sliders("Shape/Waist.bsd", [(0, new Vector3(0, 0, by))]);

    /// <param name="boots">The mesh the boots are made from.</param>
    private void Sets(string boots = "shape.nif")
    {
        var waist = BodySlideMods.Slider("Waist", "Waist.bsd");
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", waist + BodySlideMods.Slider("Belt", "Belt.bsd", "zap=\"true\""))
            + BodySlideMods.RealSet("Boots, &amp; more; 'x'", "boots", waist).Replace("shape.nif", boots, StringComparison.Ordinal));
        _mods.Sets("Mod", "b.osp", BodySlideMods.RealSet("Dress", "men", waist));
    }

    private void ShouldBeMoved(string mesh, float by) => (Vertices(mesh)[0].Z - BodySlideMods.Vertices(new MemoryStream(BodySlideMods.Boots))[0].Z).ShouldBe(by, 0.01f);

    private List<Vector3> Vertices(string mesh) => BodySlideMods.Vertices(File.OpenRead(Path.Combine(Mod, "meshes", mesh)));

    private string Read(string mesh) => File.ReadAllText(Path.Combine(Mod, "meshes", mesh));

    private IEnumerable<string> Files() => Directory.EnumerateFiles(Path.Combine(Mod, "meshes")).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal);

    // of the runs, and of the folders their files were first in
    private IEnumerable<string> Leftovers() =>
        new[] { _mods.Tree.Path("cache/runs"), _mods.Tree.Path("project/runs") }.Where(Directory.Exists).SelectMany(Directory.EnumerateFileSystemEntries);
}
