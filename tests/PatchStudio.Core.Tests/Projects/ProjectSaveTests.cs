// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>A save writes only what changed since the project was read from or written to the folder.</summary>
public sealed class ProjectSaveTests
{
    private static readonly FormKey Cuirass = FormKey.Factory("000801:Base.esm");
    private static readonly FormKey Boots = FormKey.Factory("000802:Base.esm");

    [Fact]
    public void SavingAgainWritesNothingAndAfterAnEditOnlyTheEditedLayersFileAndAfterARenameOnlyTheManifest()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = Generated();
        ProjectFolder.Create(path, project);
        var before = Stamps(path);

        ProjectFolder.Save(path, project);

        Stamps(path).ShouldBe(before);
        var edited = LayerOperations.Rename(project with { Layers = [.. project.Layers.Select(l => l.Id == "hand" ? l with { Rules = [Rule.For(new Edit(Boots, new SetName("Boots")))] } : l)] }, "hand", "Hand Made");
        ProjectFolder.Save(path, edited);

        var edits = Stamps(path);
        Changed(before, edits).ShouldBe(["layers/hand.xml"]);
        ProjectFolder.Save(path, edited with { Name = "Renamed" });

        Changed(edits, Stamps(path)).ShouldBe(["project.xml"]);
        ProjectFolder.Load(path).Unwrap().Project.SameAs(edited with { Name = "Renamed" }).ShouldBeTrue();
    }

    [Fact]
    public void AProjectReadBackSavesWithoutWritingAnythingAndItsGeneratedContentKeepsTheNameItWasReadUnder()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Generated());
        var before = Stamps(path);
        var loaded = ProjectFolder.Load(path).Unwrap().Project;

        ProjectFolder.Save(path, loaded);

        Stamps(path).ShouldBe(before);
        var run = loaded.Layers.Single(l => l.Id == "run");
        Path.Combine(path, "runs", LayerXml.ContentHash(run) + ".xml").ShouldBe(Directory.GetFiles(Path.Combine(path, "runs"), "*.xml").ShouldHaveSingleItem());
        ProjectFolder.Create(tree.Path("Copy"), loaded);
        ProjectFolder.Load(tree.Path("Copy")).Unwrap().Project.SameAs(loaded).ShouldBeTrue();
        ProjectFolder.Load(tree.Path("Copy")).Unwrap().Project.Layers.Single(l => l.Id == "run").Carried.Single().FormKey.ShouldBe(Cuirass);
    }

    [Fact]
    public void AFileChangedOnDiskSinceItWasWrittenIsWrittenAgainOnlyWhenAskedToAndWhatAnEarlierSaveLeftHalfWayIsRemoved()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = Generated();
        ProjectFolder.Create(path, project);
        var annotations = Path.Combine(path, "annotations.xml");
        var written = File.ReadAllText(annotations);
        File.WriteAllText(annotations, written.Replace("<annotations", "<annotations ", StringComparison.Ordinal));
        var leftover = tree.Dir("P/runs/.staging-left");
        tree.File("P/runs/.staging-left/RecordData.yaml", "half");
        var before = Stamps(path);

        Should.Throw<ProblemException>(() => ProjectFolder.Save(path, project)).Problem.ShouldBe(new ProjectFilesChanged(annotations));
        Stamps(path).ShouldBe(before);
        ProjectFolder.Save(path, project, overwrite: true);

        File.ReadAllText(annotations).ShouldBe(written);
        Directory.Exists(leftover).ShouldBeFalse();
        Directory.GetDirectories(Path.Combine(path, "runs")).Select(Path.GetFileName).ShouldBe([LayerXml.ContentHash(project.Layers.Single(l => l.Id == "run"))]);
    }

    [Fact]
    public void WhatALayerKeepsBesideItselfStaysWithItAndThatOfALayerNoLongerThereGoesOnSave()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = Generated();
        ProjectFolder.Create(path, project with { Layers = [.. project.Layers, new RulesLayer("gone", "Gone", EspWriter.Id)], Stack = [.. project.Stack, new LayerItem("gone")] });
        var (kept, gone) = (ProjectFolder.LayerOwn(path, "hand"), ProjectFolder.LayerOwn(path, "gone"));
        tree.File("P/layers/hand/summary/index.html", "kept");
        tree.File("P/layers/gone/summary/index.html", "gone");

        ProjectFolder.Save(path, project with { Name = "Again" });

        kept.ShouldBe(tree.Path("P/layers/hand"));
        File.ReadAllText(Path.Combine(kept, "summary", "index.html")).ShouldBe("kept");
        Directory.Exists(gone).ShouldBeFalse();
    }

    [Fact]
    public void SavingFromAWindowOpenedEarlierIsRefusedUntilAskedToWriteOverWhatAnotherSaved()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Generated());
        var first = ProjectFolder.Load(path).Unwrap().Project;
        var second = ProjectFolder.Load(path).Unwrap().Project;
        ProjectFolder.Save(path, second with { Layers = [.. second.Layers, new RulesLayer("new", "New", EspWriter.Id)], Stack = [.. second.Stack, new LayerItem("new")] });
        var before = Stamps(path);
        var renamed = first with { Name = "Renamed" };

        Should.Throw<ProblemException>(() => ProjectFolder.Save(path, renamed)).Problem.ShouldBe(new ProjectFilesChanged(Path.Combine(path, "project.xml")));

        Stamps(path).ShouldBe(before);
        ProjectFolder.Load(path).Unwrap().Project.Layers.Select(l => l.Id).ShouldContain("new");
        ProjectFolder.Save(path, renamed, overwrite: true);
        ProjectFolder.Load(path).Unwrap().Project.SameAs(renamed).ShouldBeTrue();
        File.Exists(Path.Combine(path, "layers", "new.xml")).ShouldBeFalse();
        ProjectFolder.Save(path, renamed with { Name = "Again" });
        Should.Throw<ProblemException>(() => ProjectFolder.Save(path, second)).Problem.ShouldBeOfType<ProjectFilesChanged>();
    }

    [Fact]
    public void ALayerFileAnotherWindowAddedOrEditedIsNeitherRemovedNorWrittenOver()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Generated());
        var project = ProjectFolder.Load(path).Unwrap().Project;
        var added = tree.File("P/layers/theirs.xml", "<layer/>");

        Should.Throw<ProblemException>(() => ProjectFolder.Save(path, project with { Name = "Again" })).Problem.ShouldBe(new ProjectFilesChanged(added));

        File.Delete(added);
        var hand = Path.Combine(path, "layers", "hand.xml");
        File.WriteAllText(hand, "<layer/>");
        var edited = LayerOperations.Rename(project, "hand", "Mine");
        Should.Throw<ProblemException>(() => ProjectFolder.Save(path, edited)).Problem.ShouldBe(new ProjectFilesChanged(hand));
        File.ReadAllText(hand).ShouldBe("<layer/>");
    }

    [Fact]
    public void ContentAnotherWindowIsStillSavingStaysAndWhatAStoppedSaveLeftBeforeTheProjectWasOpenedGoes()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Generated());
        tree.File("P/runs/stopped/files/a.nif", "left");
        var project = ProjectFolder.Load(path).Unwrap().Project;
        tree.File("P/runs/theirs/files/a.nif", "being saved");

        ProjectFolder.Save(path, project with { Name = "Again" });

        Directory.Exists(tree.Path("P/runs/stopped")).ShouldBeFalse();
        File.ReadAllText(tree.Path("P/runs/theirs/files/a.nif")).ShouldBe("being saved");
    }

    [Fact]
    public void ASaveLeavesAloneWhatAnotherSaveIsStillStaging()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = Generated();
        ProjectFolder.Create(path, project);
        var runs = Path.Combine(path, "runs");
        using var other = RunContents.Stage(runs, project.Layers.Single(l => l.Id == "run") with { Carried = [Stored(12)] });

        ProjectFolder.Save(path, project with { Name = "Again" });

        Directory.Exists(other.Staging!.Path).ShouldBeTrue();
        RunContents.Place(runs, other, files: true);
        Directory.Exists(Path.Combine(runs, other.Name)).ShouldBeTrue();
    }

    [Fact]
    public void AGeneratedLayersRecordsDeletedFromTheFolderAreWrittenAgainOnTheNextSave()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = Generated();
        ProjectFolder.Create(path, project);
        Directory.Delete(Path.Combine(path, "runs", LayerXml.ContentHash(project.Layers.Single(l => l.Id == "run"))!), recursive: true);

        ProjectFolder.Save(path, project);

        ProjectFolder.Load(path).Unwrap().Project.Layers.Single(l => l.Id == "run").Carried.ShouldHaveSingleItem().FormKey.ShouldBe(Cuirass);
    }

    [Fact]
    public void TwoLayersHoldingTheSameContentAndRecordsShareItAndOneWhoseRecordsDifferDoesNot()
    {
        using var tree = new TempTree();
        var project = Generated();
        var run = project.Layers.Single(l => l.Id == "run");
        var same = run with { Id = "same", Carried = [Stored(10)] };
        var other = run with { Id = "other", Carried = [Stored(11)] };

        ProjectFolder.Create(tree.Path("P"), project with { Layers = [.. project.Layers, same, other], Stack = [.. project.Stack, new LayerItem("same"), new LayerItem("other")] });

        LayerXml.ContentHash(same).ShouldBe(LayerXml.ContentHash(run));
        LayerXml.ContentHash(other).ShouldNotBe(LayerXml.ContentHash(run));
        Directory.GetFiles(tree.Path("P/runs"), "*.xml").Length.ShouldBe(2);
    }

    // a layer made by hand and a generated one storing a record
    private static Project Generated()
    {
        RulesLayer[] layers =
        [
            new RulesLayer("hand", "Hand", EspWriter.Id, [Rule.For(new Edit(Boots, new SetName("Hand")))], []),
            new RulesLayer("run", "Run", EspWriter.Id, [new Rule(new FormIs(Cuirass), [new CarryField("Weight")])], [])
            {
                Run = new LayerRun("x:run", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch),
                Carried = [Stored(10)],
            },
        ];
        return new Project("P", null, layers, [.. layers.Select(l => new LayerItem(l.Id))]) { Flags = new Dictionary<FormKey, FlagKind> { [Cuirass] = FlagKind.Done } };
    }

    private static Armor Stored(float weight) => new(Cuirass, SkyrimRelease.SkyrimSE) { EditorID = "Cuirass", Weight = weight };

    private static Dictionary<string, DateTime> Stamps(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), File.GetLastWriteTimeUtc);

    private static List<string> Changed(Dictionary<string, DateTime> before, Dictionary<string, DateTime> after) =>
        [.. after.Where(a => !before.TryGetValue(a.Key, out var was) || was != a.Value).Select(a => a.Key), .. before.Keys.Where(k => !after.ContainsKey(k))];
}
