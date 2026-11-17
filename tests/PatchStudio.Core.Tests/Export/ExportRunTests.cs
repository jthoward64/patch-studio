// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class ExportRunTests
{
    [Fact]
    public void AFolderExportRemovesOnlyTheFilesAnEarlierExportWroteThatItNoLongerWrites()
    {
        using var tree = new TempTree();
        var session = Session(tree);
        var output = tree.Path("out");
        ExportRun.Write(session, [ExportPresets.Plugin], output, "Old", zip: false);
        tree.File("out/keep.txt", "mine");
        tree.File("escape.txt", "outside");
        File.AppendAllLines(Path.Combine(output, ExportRun.Manifest), ["../escape.txt", "keep.txt.missing"]);

        var result = ExportRun.Write(session, [ExportPresets.Plugin], output, "New", zip: false);

        result.Files.ShouldBe(["New.esp"]);
        Directory.GetFiles(output).Select(Path.GetFileName).Order(StringComparer.Ordinal).ShouldBe([ExportRun.Manifest, "New.esp", "keep.txt"]);
        File.Exists(tree.Path("escape.txt")).ShouldBeTrue();
        File.ReadAllLines(Path.Combine(output, ExportRun.Manifest)).ShouldBe(["New.esp"]);
    }

    [Fact]
    public void PreviewsWhatAnExportWouldWriteWithoutKeepingIt()
    {
        using var tree = new TempTree();
        var session = Session(tree);

        var (files, result) = ExportPreview.Of(session, [ExportPresets.Plugin], "Mine", perPlugin: false);

        result.Problems.ShouldBeEmpty();
        var plugin = files.ShouldHaveSingleItem();
        plugin.Path.ShouldBe("Mine.esp");
        plugin.Size.ShouldBeGreaterThan(0);
        plugin.Text.ShouldBeNull();
    }

    [Fact]
    public void WritesSeveralPresetsIntoOneArchive()
    {
        using var tree = new TempTree();
        var session = Session(tree);

        var result = ExportRun.Write(session, [ExportPresets.Plugin, ExportPresets.Frameworks], tree.Path("out"), "Mine", zip: true);

        result.Files.ShouldBe(["Mine.zip"]);
        using var archive = ZipFile.OpenRead(tree.Path("out/Mine.zip"));
        archive.Entries.Select(e => e.FullName.Replace('\\', '/')).Order(StringComparer.Ordinal)
            .ShouldBe(["Frameworks, then plugin/Mine.esp", "Plugin only/Mine.esp"]);
    }

    private static ProjectSession Session(TempTree tree)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var session = new ProjectSession(data, new Project(Guid.Empty, []), []);
        session.Do([new AddManualEdit(new SetName(cuirass.FormKey, "Plate"))]);
        return session;
    }
}
