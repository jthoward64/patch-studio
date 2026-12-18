// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

/// <summary>Projects whose layers hold files and make no Edits, so their export has no plugin.</summary>
public sealed class FilesOnlyExportTests
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ItsExportInstalledInTheModlistIsKnownAsItsOwnWhenTheProjectOpensAgain(bool zip)
    {
        using var tree = new TempTree();
        var first = WithFiles(tree, "+Base\n");
        first.HeldFiles().ShouldBe(2);

        var result = ExportRun.Write(first, ExportFormat.Plugin, zip ? new ExportArchive(tree.Path("zips/Out.zip")) : new ExportFolder(tree.Path($"{Mods}/Out")));

        result.Problems.ShouldBeEmpty();
        if (zip)
        {
            ZipFile.ExtractToDirectory(tree.Path("zips/Out.zip"), tree.Path($"{Mods}/Out"));
        }
        ExportedMods.Listed(tree.Path($"{Mods}/Out")).ShouldBe(["meshes/a.nif", "textures/b.dds"], ignoreOrder: true);
        var again = Open(tree, "+Out\n+Base\n", first.Project);
        var installed = again.Installed.ShouldNotBeNull();
        installed.Mods.ShouldBe(["Out"]);
        installed.Plugins.ShouldBeEmpty();
        again.OutputProblems.ShouldBeEmpty();
        Read(again, "meshes/a.nif").ShouldBe("base");
        again.Modlist.FileExists("textures/b.dds").ShouldBeFalse();
    }

    [Fact]
    public void AnotherProjectsExportIsAModOfTheModlistAndEveryPlaceThisOneWasExportedToIsItsOwn()
    {
        using var tree = new TempTree();
        var (first, other) = (WithFiles(tree, "+Base\n"), WithFiles(tree, "+Base\n"));
        ExportRun.Write(first, ExportFormat.Plugin, new ExportFolder(tree.Path($"{Mods}/Out"))).Problems.ShouldBeEmpty();
        ExportRun.Write(first, ExportFormat.Plugin, new ExportFolder(tree.Path($"{Mods}/Second"))).Problems.ShouldBeEmpty();

        Open(tree, "+Second\n+Out\n+Base\n", first.Project).Installed.ShouldNotBeNull().Mods.ShouldBe(["Out", "Second"], ignoreOrder: true);
        var elsewhere = Open(tree, "+Second\n+Out\n+Base\n", other.Project);
        elsewhere.Installed.ShouldBeNull();
        Read(elsewhere, "meshes/a.nif").ShouldBe("made");

        // the folder is the last project's that exported to it
        ExportRun.Write(other, ExportFormat.Plugin, new ExportFolder(tree.Path($"{Mods}/Out"))).Problems.ShouldBeEmpty();
        Open(tree, "+Out\n+Base\n", first.Project).Installed.ShouldBeNull();
        Open(tree, "+Out\n+Base\n", other.Project).Installed.ShouldNotBeNull().Mods.ShouldBe(["Out"]);
    }

    private static ProjectSession WithFiles(TempTree tree, string mods)
    {
        tree.File($"{Mods}/Base/meshes/a.nif", "base");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "");
        var session = Open(tree, mods, Project.New("Out", null));
        session.Generate("files", RunFiles.Step(RunFiles.Made(session.LayerRoot, ("meshes/a.nif", "made"), ("textures/b.dds", "made"))));
        return session;
    }

    private static string Read(ProjectSession session, string path)
    {
        using var reader = new StreamReader(session.Modlist.OpenFile(path).ShouldNotBeNull());
        return reader.ReadToEnd();
    }

    private static ProjectSession Open(TempTree tree, string mods, Project project)
    {
        foreach (var mod in mods.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            tree.Dir($"{Mods}/{mod[1..]}");
        }
        return ProjectSession.Open(TestAmethyst.Profile(tree, mods), project, [], options: SessionOptions.Default with { Layers = tree.Path("layers") });
    }
}
