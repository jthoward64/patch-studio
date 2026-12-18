// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>The files runs write, from the run through undo, saving and passing a project on, to its export, their content on disk throughout.</summary>
public sealed class LayerFilesTests
{
    [Fact]
    public void TakingWhatARunWroteMovesItsOwnFilesCopiesAModsAndLeavesOutAPathOutOfTheDataFolder()
    {
        using var tree = new TempTree();
        var folder = LayerFolder.In(tree.Path("layers"));
        var written = folder.Beside("written");
        File.WriteAllText(Path.Combine(written, "1"), "made");
        File.SetLastWriteTimeUtc(Path.Combine(written, "1"), new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        var mod = tree.File("mods/a.dds", "theirs");

        var files = LayerFiles.Take(
            new Dictionary<string, WrittenFile> { ["meshes/made.nif"] = new(Path.Combine(written, "1")), ["textures/moved.dds"] = new(mod), ["../out.txt"] = new(mod) }, written, folder, TestContext.Current.CancellationToken);

        files.Texts().ShouldBe(new Dictionary<string, string> { ["meshes/made.nif"] = "made", ["textures/moved.dds"] = "theirs" }, ignoreOrder: true);
        files.List["meshes/made.nif"].ShouldBe(new LayerFile(4, new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData("made"u8))));
        File.ReadAllText(mod).ShouldBe("theirs");
        Directory.EnumerateFiles(written).ShouldBeEmpty();
        folder.Discard();
        Directory.EnumerateFileSystemEntries(tree.Path("layers")).ShouldBeEmpty();
    }

    [Fact]
    public void WhatARerunReplacedStaysWhileUndoOrRedoReachesItAndGoesOnceNothingDoes()
    {
        using var tree = new TempTree();
        var session = Open(tree);
        Generate(session, "t", ("a.nif", "first"));
        Rerun(session, "t", ("a.nif", "second"));

        Runs(tree.Path("layers")).ShouldBe(2);
        session.Undo();
        Texts(session, "t")["a.nif"].ShouldBe("first");
        session.Redo();
        Texts(session, "t")["a.nif"].ShouldBe("second");
        session.Undo();
        session.Edit(p => LayerOperations.Rename(p, "t", "Kept"));

        Runs(tree.Path("layers")).ShouldBe(1);
        Texts(session, "t")["a.nif"].ShouldBe("first");
        session.Close();
        Directory.EnumerateFileSystemEntries(tree.Path("layers")).ShouldBeEmpty();
    }

    [Fact]
    public void SavingPutsTheFilesInTheProjectAndWhatUndoStillReachesStaysThereUntilASaveAfterItIsClosed()
    {
        using var tree = new TempTree();
        var (session, path) = (Open(tree), tree.Path("P"));
        Generate(session, "t", ("meshes/a.nif", "first"), ("b.ini", "same"));
        ProjectFolder.Create(path, session.Project);
        session.Folder = path;

        Directory.EnumerateFileSystemEntries(tree.Path("layers")).ShouldBeEmpty();
        Rerun(session, "t", ("meshes/a.nif", "second"));
        session.LayerRoot.ShouldBe(Path.Combine(path, "runs"));
        Loaded(path)["meshes/a.nif"].ShouldBe("first");
        ProjectFolder.Save(path, session.Project);

        Loaded(path).ShouldBe(new Dictionary<string, string> { ["meshes/a.nif"] = "second" });
        Directory.GetDirectories(Path.Combine(path, "runs")).Length.ShouldBe(2);
        session.Undo();
        ProjectFolder.Save(path, session.Project);
        Loaded(path).ShouldBe(new Dictionary<string, string> { ["meshes/a.nif"] = "first", ["b.ini"] = "same" }, ignoreOrder: true);
        session.Redo();
        Texts(session, "t")["meshes/a.nif"].ShouldBe("second");
        session.Close();
        ProjectFolder.Save(path, ProjectFolder.Load(path).Unwrap().Project);

        Directory.GetDirectories(Path.Combine(path, "runs")).Length.ShouldBe(1);
        Loaded(path)["b.ini"].ShouldBe("same");
    }

    [Fact]
    public void SavingElsewhereOrOntoAnotherDriveCopiesTheFilesAndLeavesTheFirstFolderWhole()
    {
        using var tree = new TempTree();
        // another file system where there is one
        var root = Directory.Exists("/dev/shm") ? Directory.CreateTempSubdirectory("patchstudio-").FullName : tree.Path("layers");
        var shared = Directory.Exists("/dev/shm") ? $"/dev/shm/patchstudio-{Guid.NewGuid():N}" : root;
        try
        {
            var files = RunFiles.Made(shared, ("meshes/a.nif", "first"));
            var project = With(files);
            ProjectFolder.Create(tree.Path("P"), project);

            Directory.EnumerateFileSystemEntries(shared).ShouldBeEmpty();
            ProjectFolder.Create(tree.Path("Q"), project);

            (Loaded(tree.Path("P"))["meshes/a.nif"], Loaded(tree.Path("Q"))["meshes/a.nif"], files.Texts()["meshes/a.nif"]).ShouldBe(("first", "first", "first"));
            Directory.Delete(tree.Path("P"), recursive: true);
            files.Texts()["meshes/a.nif"].ShouldBe("first");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            if (Directory.Exists(shared))
            {
                Directory.Delete(shared, recursive: true);
            }
        }
    }

    [Fact]
    public void ASaveThatStoppedBeforeNamingItsContentIsMadeAgainWhole()
    {
        using var tree = new TempTree();
        var project = With(RunFiles.Made(tree.Path("layers"), ("a.nif", "whole")));
        ProjectFolder.Create(tree.Path("first"), project);
        var name = Path.GetFileName(Directory.GetDirectories(tree.Path("first/runs")).Single());
        ProjectFolder.Create(tree.Path("P"), Project.New("P", null));
        tree.File($"P/runs/{name}/files/a.nif", "half!");
        File.SetLastWriteTimeUtc(tree.Path($"P/runs/{name}/files/a.nif"), project.Layers[0].Files.List["a.nif"].Written);

        ProjectFolder.Save(tree.Path("P"), project);

        Loaded(tree.Path("P"))["a.nif"].ShouldBe("whole");
    }

    [Fact]
    public void WhatACrashLeftIsRemovedWhileWhatAnotherCopyOfTheAppHoldsStays()
    {
        using var tree = new TempTree();
        var layers = tree.Dir("layers");
        tree.File("layers/.staging-crashed/files/a.nif", "left");
        tree.File("layers/.staging-crashed.lock");
        tree.File("layers/.staging-running/files/a.nif", "in use");
        using var other = new FileStream(tree.Path("layers/.staging-running.lock"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        var mine = LayerFolder.In(layers);

        Directory.Exists(tree.Path("layers/.staging-crashed")).ShouldBeFalse();
        File.ReadAllText(tree.Path("layers/.staging-running/files/a.nif")).ShouldBe("in use");
        mine.Discard();
    }

    [Fact]
    public void AnExportWritesTheFilesWithTheirTimesLeavesUnchangedOnesAndSaysWhichAreGoneOrChanged()
    {
        using var tree = new TempTree();
        var session = Open(tree);
        Generate(session, "t", ("meshes/a.nif", "aaaa"), ("b.ini", "bbbb"), ("c.ini", "cccc"));
        Generate(session, "above", ("c.ini", "above"));
        var out_ = tree.Path("out");

        var first = session.ExportAs(ExportFormat.Plugin, out_, "Out");

        first.Problems.ShouldBeEmpty();
        (Text(out_, "meshes/a.nif"), Text(out_, "b.ini"), Text(out_, "c.ini")).ShouldBe(("aaaa", "bbbb", "above"));
        var listed = session.Project.Layers.Single(l => l.Id == "t").Files.List;
        File.GetLastWriteTimeUtc(Path.Combine(out_, "b.ini")).ShouldBe(listed["b.ini"].Written);
        ExportedMods.Listed(out_).ShouldBe(["meshes/a.nif", "b.ini", "c.ini"], ignoreOrder: true);
        // an unchanged file is not written again, which what its size and time do not tell shows
        File.WriteAllText(Path.Combine(out_, "b.ini"), "BBBB");
        File.SetLastWriteTimeUtc(Path.Combine(out_, "b.ini"), listed["b.ini"].Written);
        File.WriteAllText(Path.Combine(out_, "meshes/a.nif"), "edited");
        session.ExportAs(ExportFormat.Plugin, out_, "Out").Problems.ShouldBeEmpty();
        (Text(out_, "meshes/a.nif"), Text(out_, "b.ini")).ShouldBe(("aaaa", "BBBB"));

        ProjectFolder.Create(tree.Path("P"), session.Project);
        var kept = Directory.GetFiles(tree.Path("P/runs"), "a.nif", SearchOption.AllDirectories).Single();
        File.Delete(kept);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(kept))!, "b.ini"), "other");
        File.Delete(Path.Combine(out_, "b.ini"));

        var broken = session.ExportAs(ExportFormat.Plugin, out_, "Out");

        broken.Problems.ShouldBe([new LayerFileChanged("b.ini")]);
        broken.Complete.ShouldBeFalse();
        Text(out_, "meshes/a.nif").ShouldBe("aaaa");
        var elsewhere = ExportRun.Write(session, ExportFormat.Plugin, new ExportArchive(tree.Path("zip/Out.zip")));
        elsewhere.Problems.ShouldBe([new LayerFileGone("meshes/a.nif"), new LayerFileChanged("b.ini")], ignoreOrder: true);
        using var zip = ZipFile.OpenRead(tree.Path("zip/Out.zip"));
        zip.Entries.Select(e => e.FullName).ShouldBe(["c.ini", "meta.ini", ExportedMods.Marker], ignoreOrder: true);
    }

    [Fact]
    public void APreviewListsTheFilesAndReadsTheirTextOnlyWhenAskedForIt()
    {
        using var tree = new TempTree();
        var session = Open(tree);
        Generate(session, "t", ("a.ini", "settings"), ("long.txt", new string('x', 600_000)), ("gone.txt", "gone"), ("b.nif", "mesh"));

        var (files, result) = ExportPreview.Of(session, ExportFormat.Plugin);
        File.Delete(Directory.GetFiles(tree.Path("layers"), "gone.txt", SearchOption.AllDirectories).Single());

        result.Problems.ShouldBeEmpty();
        files.Select(f => (f.Path, f.Size)).ShouldBe([("a.ini", 8), ("b.nif", 4), ("gone.txt", 4), ("long.txt", 600_000), ("meta.ini", files.Single(f => f.Path == "meta.ini").Size)]);
        var texts = files.ToDictionary(f => f.Path, f => f.Text);
        (texts["a.ini"], texts["b.nif"], texts["gone.txt"]).ShouldBe(("settings", null, null));
        texts["long.txt"]!.Length.ShouldBe((512 * 1024) + 2);
    }

    [Fact]
    public void AProjectsZipCarriesTheFilesAndLayersTakenFromItKeepThemOnceTheZipIsGone()
    {
        using var tree = new TempTree();
        var files = RunFiles.Made(tree.Path("layers"), ("meshes/a.nif", "first"), ("b.ini", "b"));
        using var held = files.Hold();
        var project = With(files);
        project = project with { Layers = [.. project.Layers, project.Layers[0] with { Id = "twin" }], Stack = [.. project.Stack, new LayerItem("twin")] };

        ProjectArchive.Export(project, tree.Path("p.zip"));

        files.Texts()["meshes/a.nif"].ShouldBe("first");
        ProjectArchive.Import(tree.Path("p.zip"), tree.Path("unpacked")).Unwrap().Project.Layers.ShouldAllBe(l => l.Files.Equals(files));
        Loaded(tree.Path("unpacked"))["meshes/a.nif"].ShouldBe("first");
        var read = ProjectArchive.Read(tree.Path("p.zip"), tree.Path("taken")).Unwrap().Project;
        File.Delete(tree.Path("p.zip"));
        using (LayerHolds.Of(read))
        {
            read.Layers.ShouldAllBe(l => l.Files.Texts()["meshes/a.nif"] == "first" && l.Files.Texts()["b.ini"] == "b");
        }
        Directory.EnumerateFileSystemEntries(tree.Path("taken")).ShouldBeEmpty();
    }

    private static int Runs(string root) => Directory.GetDirectories(root).Length;

    private static string Text(string folder, string path) => File.ReadAllText(Path.Combine(folder, path));

    private static IReadOnlyDictionary<string, string> Texts(ProjectSession session, string layer) => session.Project.Layers.Single(l => l.Id == layer).Files.Texts();

    private static IReadOnlyDictionary<string, string> Loaded(string path) => ProjectFolder.Load(path).Unwrap().Project.Layers.First(l => l.Run is not null).Files.Texts();

    // as the App does: held from the run until the layer has them
    private static void Generate(ProjectSession session, string id, params (string, string)[] written)
    {
        var files = RunFiles.Made(session.LayerRoot, written);
        using var held = files.Hold();
        session.Generate(id, RunFiles.Step(files));
    }

    private static void Rerun(ProjectSession session, string id, params (string, string)[] written)
    {
        var files = RunFiles.Made(session.LayerRoot, written);
        using var held = files.Hold();
        session.Rerun(id, RunFiles.Step(files));
    }

    private static Project With(LayerFiles files) => new(
        "P", null, [new RulesLayer("t", "Tool", EspWriter.Id) { Run = new LayerRun("x:tool", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch), Files = files }], [new LayerItem("t")]);

    internal static ProjectSession Open(TempTree tree, string? layers = null)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE).WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return new ProjectSession(
            GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), [], options: SessionOptions.Default with { Layers = layers ?? tree.Path("layers") });
    }
}
