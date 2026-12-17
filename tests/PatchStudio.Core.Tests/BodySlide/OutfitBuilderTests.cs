// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>Builds with a script in BodySlide's place, which reads the project it is handed as BodySlide does and writes into each mesh what it was made from.</summary>
public sealed class OutfitBuilderTests : IDisposable
{
    private static readonly OutfitId Dress = new("a.osp", "Dress");
    private static readonly OutfitId DressMen = new("b.osp", "Dress");
    private static readonly OutfitId Boots = new("a.osp", "Boots, & more; 'x'");
    private readonly BodySlideMods _mods = new();
    private readonly string _runs;

    public OutfitBuilderTests()
    {
        _mods.Shape("Mod", "Shape/shape.nif");
        _mods.Sets("Mod", "a.osp", BodySlideMods.Set("Dress", "dress", """<Slider name="Belt" zap="true"><Data target="S" local="true">shape.nif\Belt</Data></Slider>""")
            + BodySlideMods.Set("Boots, &amp; more; 'x'", "boots"));
        _mods.Sets("Mod", "b.osp", BodySlideMods.Set("Dress", "men"));
        _mods.File("Mod", "SliderPresets/Slim.xml", """<SliderPresets><Preset name="Slim"><SetSlider name="Waist" size="big" value="40"/></Preset></SliderPresets>""");
        _mods.File("Mod", "SliderPresets/Curvy.xml", """<SliderPresets><Preset name="Curvy"><SetSlider name="Waist" size="both" value="90"/></Preset></SliderPresets>""");
        _runs = _mods.Tree.Path("started");
        // one mesh a name under SliderSets: "<outfit's number> <preset's values> <zaps> <tri or not>"
        Program = Script("""
            app="$BSOS_APPDIR"; out="$BSOS_OUTPUT_DATA_PATH"; root="$BSOS_GAME_DATA_PATH/CalienteTools/BodySlide"; tri=no
            for a in "$@"; do [ "$a" = -tri ] && tri=yes; done
            values=$(grep -o 'size="[a-z]*" value="[0-9]*"' "$root"/SliderPresets/*.xml | tr -d '\n')
            for n in $(grep -o 'Member name="[0-9]*"' "$root"/SliderGroups/*.xml | grep -o '[0-9]*'); do
              osp="$root/SliderSets/$n.osp"
              file=$(sed -n 's:.*<OutputFile>\(.*\)</OutputFile>.*:\1:p' "$osp")
              dir="$out/$(sed -n 's:.*<OutputPath>\(.*\)</OutputPath>.*:\1:p' "$osp" | tr '\\' /)"
              echo "x: Processing '$n' (1 of 1)..." >> "$app/Log_BS.txt"
              [ -e "$CRASH" ] && grep -q "$file" "$CRASH" && exit 139
              if [ -e "$BAD" ] && grep -q "$file" "$BAD"; then bad="$bad $n"; continue; fi
              mkdir -p "$dir"
              for w in 0 1; do echo "$(cat "$root/ShapeData/Shape/shape.nif") $values $(grep -o "project=\"$n\"[^/]*" "$app/BuildSelection.xml" | cut -d' ' -f2-)" > "$dir/${file}_$w.nif"; done
              [ $tri = yes ] && echo tri > "$dir/$file.tri"
            done
            for n in $bad; do echo "x: Failed to build '$n': Unable to load input nif" >> "$app/Log_BS.txt"; done
            [ -n "$bad" ] && sleep 60
            echo "x: All command-line build sets processed successfully!" >> "$app/Log_BS.txt"
            """);
    }

    private BodySlideProgram Program { get; set; }

    private string Mod => _mods.Tree.Path("out");

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void OnlyWhatChangedIsBuiltAndWhatNoLayerAsksForIsTakenOut()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        var session = Open(Choices("Slim", Dress, Boots));

        Build(session).ShouldBe((2, 0));
        Read("dress_0.nif").ShouldContain("""size="big" value="40""");
        Files().ShouldBe(["boots_0.nif", "boots_1.nif", "dress_0.nif", "dress_1.nif"]);
        Build(session).ShouldBe((0, 0));
        Started().ShouldBe(1);

        Choose(session, Choices("Slim", Dress, Boots) with { Zaps = new Dictionary<OutfitId, IReadOnlyDictionary<string, bool>> { [Dress] = new Dictionary<string, bool> { ["Belt"] = true } } });
        Build(session).ShouldBe((1, 0));
        Read("dress_0.nif").ShouldContain("""zap="Belt" choice="true""");

        Choose(session, Choices("Curvy", Dress) with { Morphs = true });
        Build(session).ShouldBe((1, 1));
        Files().ShouldBe(["dress.tri", "dress_0.nif", "dress_1.nif"]);
        Read("dress_1.nif").ShouldContain("""size="small" value="90"size="big" value="90""");

        session.Undo();
        Build(session).ShouldBe((2, 0));
        Files().ShouldBe(["boots_0.nif", "boots_1.nif", "dress_0.nif", "dress_1.nif"]);
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void OutfitsOfOneNameInTwoFilesAreEachBuiltAsTheirOwn()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");

        Build(Open(Choices("Slim", Dress, DressMen))).ShouldBe((2, 0));

        Files().ShouldBe(["dress_0.nif", "dress_1.nif", "men_0.nif", "men_1.nif"]);
    }

    [Fact]
    public void OutfitsThatSpellAFolderDifferentlyAreBuiltIntoOne()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        _mods.Sets("Mod", "c.osp", BodySlideMods.Set("Upper", "Upper").Replace("meshes", "Meshes", StringComparison.Ordinal));
        var session = Open(Choices("Slim", Dress, new("c.osp", "Upper")));

        Build(session).ShouldBe((2, 0));

        Files().ShouldBe(["Upper_0.nif", "Upper_1.nif", "dress_0.nif", "dress_1.nif"]);
        Directory.GetDirectories(Mod).ShouldHaveSingleItem();
        Build(session).ShouldBe((0, 0));
    }

    [Fact]
    public void AChangedSourceIsBuiltAgainAndAnOutfitThatCannotBeBuiltNowKeepsItsLastFiles()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        Build(Open(Choices("Slim", Dress)));
        _mods.File("Mod", "ShapeData/Shape/shape.nif", "another shape");

        Build(Open(Choices("Slim", Dress))).ShouldBe((1, 0));
        Read("dress_0.nif").ShouldStartWith("another shape");

        var status = Builder(Open(Choices("Gone", Dress))).Status(Mod);
        (status.Todo.Count, status.Gone.Count, status.Plan.Problems.Count).ShouldBe((0, 0, 1));
    }

    [Fact]
    public void AFailedOutfitIsNamedAndTheOthersAreKeptThoughItsDialogWouldWaitForEver()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        _mods.Tree.File("bad", "boots");
        var session = Open(Choices("Slim", Dress, Boots));
        var builder = Builder(session);

        var outcome = builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken);

        (outcome.Failed.ShouldHaveSingleItem().Build.Outfit.Id, outcome.Failed[0].Reason, outcome.Built).ShouldBe((Boots, "Unable to load input nif", 1));
        Files().ShouldBe(["dress_0.nif", "dress_1.nif"]);
        builder.Status(Mod).Todo.ShouldHaveSingleItem().Build.Outfit.Id.ShouldBe(Boots);
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void BodySlideItselfIsStoppedAtTheDialogOverAMeshItCannotRead()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("BODYSLIDE") is { Length: > 0 }, "BODYSLIDE names no installed BodySlide");
        Program = new(Environment.GetEnvironmentVariable("BODYSLIDE")!);
        var builder = Builder(Open(Choices("Slim", Dress, Boots)));

        var outcome = builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken);

        outcome.Failed.Select(f => f.Build.Outfit.Id).ShouldBe([Dress, Boots], ignoreOrder: true);
        outcome.Failed.ShouldAllBe(f => f.Reason.Length > 0);
        outcome.Built.ShouldBe(0);
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void AnOutfitThatCrashesBodySlideIsFoundAndTheOthersAreBuiltWithoutIt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        _mods.Tree.File("crash", "dress");
        var builder = Builder(Open(Choices("Slim", Dress, DressMen, Boots)));

        var outcome = builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken);

        (outcome.Failed.ShouldHaveSingleItem().Build.Outfit.Id, outcome.Built).ShouldBe((Dress, 2));
        Files().ShouldBe(["boots_0.nif", "boots_1.nif", "men_0.nif", "men_1.nif"]);
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void ABodySlideThatDoesNotStartStopsTheBuildAndChangesNothing()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        Program = Script("exit 127");
        var builder = Builder(Open(Choices("Slim", Dress, Boots)));

        Should.Throw<BuildFailedException>(() => builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken)).Failure.ShouldBe(BuildFailure.DidNotStart);

        Started().ShouldBe(1);
        Directory.Exists(Mod).ShouldBeFalse();
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void AMeshChangedByHandIsNotBuiltOver()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        Build(Open(Choices("Slim", Dress, Boots)));
        File.WriteAllText(Path.Combine(Mod, "meshes/dress_0.nif"), "by hand");
        var session = Open(Choices("Curvy", Dress, Boots));

        Builder(session).Status(Mod).Edited.ShouldHaveSingleItem().Outfit.Id.ShouldBe(Dress);
        Build(session).ShouldBe((1, 0));

        Read("dress_0.nif").ShouldBe("by hand");
        Read("boots_0.nif").ShouldContain("90");
    }

    [Fact]
    public void AProjectOpenedAgainFindsItsBuiltFilesInTheInstalledMod()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        var session = Open(Choices("Slim", Dress));
        var builder = Builder(session);
        var mods = Path.GetDirectoryName(_mods.Load().Source.Mods.Single().Root)!;
        builder.Build(builder.Status(Path.Combine(mods, "Out")), Path.Combine(mods, "Out"), cancel: TestContext.Current.CancellationToken);

        var again = ProjectSession.Open(TestAmethyst.Profile(_mods.Tree, "+Out\n+Mod\n"), session.Project, []);

        again.BuiltFolder.ShouldBe(Path.Combine(mods, "Out"));
        again.FilesBelow().ShouldHaveSingleItem().List.Keys.ShouldBe(["meshes/dress_0.nif", "meshes/dress_1.nif"], ignoreOrder: true);
    }

    [Fact]
    public void BuiltFilesAreTheirLayersFilesForExportsArchivesAndToolsButStayInTheMod()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        var session = Open(Choices("Slim", Dress, Boots));
        Build(session);
        var mesh = Read("dress_0.nif");

        session.FilesBelow().ShouldHaveSingleItem().Open("meshes/dress_0.nif").Unwrap().Dispose();
        ExportRun.Write(session, ExportFormat.Plugin, Mod, "Out", zip: false).Problems.ShouldBeEmpty();
        ExportedMods.Listed(Mod).ShouldNotContain("meshes/dress_0.nif");
        Read("dress_0.nif").ShouldBe(mesh);
        Build(session).ShouldBe((0, 0));
        ExportRun.Write(session, ExportFormat.Plugin, _mods.Tree.Path("zips"), "Out", zip: true).Problems.ShouldBeEmpty();
        using (var zip = System.IO.Compression.ZipFile.OpenRead(_mods.Tree.Path("zips/Out.zip")))
        {
            zip.Entries.Select(e => e.FullName).ShouldContain("meshes/dress_0.nif");
        }

        session.Edit(p => LayerOperations.SetEnabled(p, "b", false));
        ExportRun.Write(session, ExportFormat.Plugin, Mod, "Out", zip: false).Problems.ShouldBeEmpty();
        Directory.Exists(Path.Combine(Mod, "meshes")).ShouldBeFalse();
    }

    [Fact]
    public void AFileOfALayerAboveWinsOverTheBuiltOneAndGivesItBackOnceItIsGone()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        var session = Open(Choices("Slim", Dress));
        Build(session);
        var over = LayerFolder.In(_mods.Tree.Path("layers"));
        Directory.CreateDirectory(Path.Combine(over.Location, "meshes"));
        var real = Path.Combine(over.Location, "meshes/dress_0.nif");
        File.WriteAllText(real, "from a tool");
        var files = new LayerFiles(new Dictionary<string, LayerFile>(StringComparer.OrdinalIgnoreCase) { ["meshes/dress_0.nif"] = LayerFile.Of(real) }, over);
        session.Edit(p => p with { Layers = [.. p.Layers, new RulesLayer("t", "Tool", EspWriter.Id) { Files = files }], Stack = [.. p.Stack, new LayerItem("t")] });

        ExportRun.Write(session, ExportFormat.Plugin, Mod, "Out", zip: false).Problems.ShouldBeEmpty();
        Read("dress_0.nif").ShouldBe("from a tool");
        Read("dress_1.nif").ShouldContain("40");
        Build(session).ShouldBe((0, 0));
        Read("dress_0.nif").ShouldBe("from a tool");

        session.Undo();
        Build(session).ShouldBe((1, 0));
        Read("dress_0.nif").ShouldContain("40");
        ExportRun.Write(session, ExportFormat.Plugin, Mod, "Out", zip: false).Problems.ShouldBeEmpty();
        Read("dress_0.nif").ShouldContain("40");
    }

    private static OutfitChoices Choices(string preset, params OutfitId[] outfits) => new() { Preset = new($"{preset}.xml", preset), Outfits = outfits.ToHashSet() };

    private static void Choose(ProjectSession session, OutfitChoices choices) => session.Edit(p => LayerOperations.Choose(p, "b", choices));

    private ProjectSession Open(OutfitChoices choices) =>
        new(_mods.Load(), new Project("P", null, [new RulesLayer("b", "Bodies", EspWriter.Id) { Outfits = choices }], [new LayerItem("b")], "b"), []) { Folder = _mods.Tree.Path("project") };

    private OutfitBuilder Builder(ProjectSession session) => new(session, Program, _mods.Tree.Path("cache"));

    private (int Built, int Removed) Build(ProjectSession session)
    {
        var builder = Builder(session);
        var outcome = builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken);
        outcome.Failed.ShouldBeEmpty();
        outcome.Kept.ShouldBeEmpty();
        return (outcome.Built, outcome.Removed);
    }

    private BodySlideProgram Script(string body)
    {
        var path = _mods.Tree.File("bodyslide", $"#!/bin/sh\necho run >> '{_runs}'\nBAD='{_mods.Tree.Path("bad")}'; CRASH='{_mods.Tree.Path("crash")}'; bad=\n{body}\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return new(path);
    }

    private int Started() => File.ReadAllLines(_runs).Length;

    private string Read(string mesh) => File.ReadAllText(Path.Combine(Mod, "meshes", mesh));

    private IEnumerable<string> Files() => Directory.EnumerateFiles(Path.Combine(Mod, "meshes")).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal);

    // of the runs, and of the folders their files were first in
    private IEnumerable<string> Leftovers() =>
        new[] { _mods.Tree.Path("cache/runs"), _mods.Tree.Path("project/runs") }.Where(Directory.Exists).SelectMany(Directory.EnumerateFileSystemEntries);
}
