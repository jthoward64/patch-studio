// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

/// <summary>The built files of layers switched off, kept aside in the mod.</summary>
public sealed class DisabledBuildsTests : IDisposable
{
    private readonly TempTree _tree = new();
    private int _made;

    public void Dispose() => _tree.Dispose();

    private string Mod => _tree.Path("mod");

    private BuiltMod Built => new(Mod);

    [Fact]
    public void ALayerSwitchedOffHasItsFilesPutAsideChangedOnesTooAndBackOnceItIsOn()
    {
        Place("1", "meshes/a.nif", "meshes/deep/b.nif");
        Place("2", "meshes/c.nif");
        _tree.File("mod/meshes/a.nif", "by hand");

        DisabledBuilds.Settle(Built, Project(off: "1"));

        InGame().ShouldBe(["meshes/c.nif"]);
        Directory.Exists(Path.Combine(Mod, "meshes/deep")).ShouldBeFalse();
        Built.Parts.Keys.ShouldBe([BuiltPart.KeyOf("2")]);
        DisabledBuilds.Sizes(Built)["1"].Files.ShouldBe(2);

        DisabledBuilds.Settle(Built, Project());

        InGame().ShouldBe(["meshes/a.nif", "meshes/c.nif", "meshes/deep/b.nif"]);
        File.ReadAllText(Path.Combine(Mod, "meshes/a.nif")).ShouldBe("by hand");
        Directory.Exists(Path.Combine(Mod, DisabledBuilds.Folder)).ShouldBeFalse();
        Built.States()[BuiltPart.KeyOf("1")].ShouldBe(BuiltState.Edited);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMoveStoppedPartWayIsFinishedEitherWayWithNothingLost(bool on)
    {
        Place("1", "a.nif", "b.nif");
        var part = Built.Parts;
        var aside = DisabledBuilds.Of(Built, "1");
        Directory.CreateDirectory(aside.Folder);
        BuiltRecord.Write(Path.Combine(aside.Folder, BuiltMod.Record), part);
        File.Move(Path.Combine(Mod, "a.nif"), Path.Combine(aside.Folder, "a.nif"));

        DisabledBuilds.Settle(Built, on ? Project() : Project(off: "1"));

        var (whole, other) = on ? (Built, aside) : (aside, Built);
        whole.States()[BuiltPart.KeyOf("1")].ShouldBe(BuiltState.Whole);
        other.Parts.ShouldBeEmpty();
        InGame().ShouldBe(on ? ["a.nif", "b.nif"] : []);
    }

    [Fact]
    public void TwoLayersOfTheSameFilesTakeTurnsAndWithBothOnTheOneThereStays()
    {
        Place("1", "a.nif");
        DisabledBuilds.Settle(Built, Project(off: "1"));
        Place("2", "a.nif");
        var second = Read("a.nif");

        DisabledBuilds.BringBack(Built, Project(off: "2"));
        Read("a.nif").ShouldNotBe(second);
        DisabledBuilds.Of(Built, "2").Parts.ShouldHaveSingleItem();

        DisabledBuilds.BringBack(Built, Project(off: "1"));
        Read("a.nif").ShouldBe(second);

        DisabledBuilds.Settle(Built, Project());
        Read("a.nif").ShouldBe(second);
        DisabledBuilds.Of(Built, "1").Parts.ShouldHaveSingleItem();
    }

    [Fact]
    public void AFileOfTheUsersInTheWayStaysAndAnExportedOneGivesWay()
    {
        Place("1", "a.nif");
        DisabledBuilds.Settle(Built, Project(off: "1"));
        _tree.File("mod/a.nif", "mine");

        DisabledBuilds.BringBack(Built, Project());
        Read("a.nif").ShouldBe("mine");

        ExportedFolder.Read(Mod).Record(_id, [new("a.nif", null)], complete: true);
        DisabledBuilds.BringBack(Built, Project());
        Read("a.nif").ShouldStartWith("1 ");
        ExportedMods.Listed(Mod).ShouldBeEmpty();
    }

    [Fact]
    public void ClearingDeletesALayersFilesWhereverTheyAreButForChangedOnes()
    {
        Place("1", "a.nif", "b.nif");
        Place("2", "c.nif");
        DisabledBuilds.Settle(Built, Project(off: "2"));
        _tree.File("mod/b.nif", "by hand");

        DisabledBuilds.Clear(Built, "2").ShouldBeEmpty();
        Directory.Exists(Path.Combine(Mod, DisabledBuilds.Folder)).ShouldBeFalse();

        DisabledBuilds.Clear(Built, "1").ShouldBe([new BuiltFileEdited("b.nif")]);
        InGame().ShouldBe(["b.nif"]);
        File.Delete(Path.Combine(Mod, "b.nif"));
        DisabledBuilds.Clear(Built, "1").ShouldBeEmpty();
        DisabledBuilds.Sizes(Built).ShouldBeEmpty();
    }

    [Fact]
    public void OnlyLayersTheProjectNoLongerHasLoseWhatIsAside()
    {
        Place("1", "a.nif");
        Place("2", "b.nif");
        DisabledBuilds.Settle(Built, Project(off: ["1", "2"]));
        var project = Project(off: ["1", "2"]);

        DisabledBuilds.Tidy(Built, project with { Layers = [project.Layers[0]], Stack = [project.Stack[0]] });
        DisabledBuilds.Sizes(Built).Keys.ShouldBe(["1"]);

        DisabledBuilds.Tidy(Built, project with { Layers = [new RulesLayer("1", "Another", EspWriter.Id)], Stack = [project.Stack[0]] });
        DisabledBuilds.Sizes(Built).ShouldBeEmpty();
    }

    [Fact]
    public void OnlyACompleteExportPutsFilesAsideOrDeletesThem()
    {
        Place("1", "a.nif");
        Place("gone", "b.nif");
        var output = new OutputFiles();
        output.Write("c.ini", []);
        ExportResult Export(bool complete) => new ExportFolder(Mod).Place(new ExportResult(["c.ini"], [], Complete: complete), output, Project(off: "1"));

        Export(complete: false);
        InGame().ShouldBe(["a.nif", "b.nif", "c.ini"]);

        Export(complete: true);
        InGame().ShouldBe(["c.ini"]);
        DisabledBuilds.Sizes(Built).Keys.ShouldBe(["1"]);
    }

    [Theory]
    [InlineData("../../out")]
    [InlineData("a/b")]
    [InlineData("")]
    public void AnyLayerIdStaysInsideTheFolder(string id) =>
        Path.GetDirectoryName(Path.GetFullPath(DisabledBuilds.Of(Built, id).Folder)).ShouldBe(Path.GetFullPath(Path.Combine(Mod, DisabledBuilds.Folder)));

    private readonly Guid _id = Guid.NewGuid();

    private Project Project(params string[] off) => new("Out", null, [Layer("1"), Layer("2")], [new LayerItem("1", !off.Contains("1")), new LayerItem("2", !off.Contains("2"))]) { Id = _id };

    private static RulesLayer Layer(string id) => new(id, id, EspWriter.Id) { Settings = new OutfitChoices() };

    private void Place(string layer, params string[] files)
    {
        var made = $"made{++_made}";
        foreach (var file in files)
        {
            _tree.File($"{made}/{file}", $"{layer} {_made} {file}");
        }
        Built.Place(_id, _tree.Path(made), new Dictionary<string, BuiltPart?> { [BuiltPart.KeyOf(layer)] = BuiltPart.Of("1", _tree.Path(made), files) with { Layer = layer } }).ShouldBeEmpty();
    }

    private string Read(string file) => File.ReadAllText(Path.Combine(Mod, file));

    private IEnumerable<string> InGame() => Directory.EnumerateFiles(Mod, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Mod, f).Replace('\\', '/')).Where(f => f[0] != '.').Order();
}
