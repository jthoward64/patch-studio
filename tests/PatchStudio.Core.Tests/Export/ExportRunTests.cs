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
        ExportRun.Write(session, ExportFormat.Plugin, output, "Old", zip: false);
        tree.File("out/keep.txt", "mine");
        tree.File("escape.txt", "outside");
        File.AppendAllLines(Path.Combine(output, ExportRun.Manifest), ["../escape.txt", "keep.txt.missing"]);

        var result = ExportRun.Write(session, ExportFormat.Plugin, output, "New", zip: false);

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

        var (files, result) = ExportPreview.Of(session, ExportFormat.Plugin, "Mine");

        result.Problems.ShouldBeEmpty();
        var plugin = files.ShouldHaveSingleItem();
        plugin.Path.ShouldBe("Mine.esp");
        plugin.Size.ShouldBeGreaterThan(0);
        plugin.Text.ShouldBeNull();
    }

    [Fact]
    public void WritesTheExportIntoOneArchiveNamedForIt()
    {
        using var tree = new TempTree();
        var session = Session(tree);

        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Mine", zip: true);

        result.Files.ShouldBe(["Mine.zip"]);
        Directory.GetFiles(tree.Path("out")).Select(Path.GetFileName).ShouldBe(["Mine.zip", ExportRun.Manifest], ignoreOrder: true);
        File.ReadAllLines(tree.Path($"out/{ExportRun.Manifest}")).ShouldBe(["Mine.zip"]);
        using var archive = ZipFile.OpenRead(tree.Path("out/Mine.zip"));
        archive.Entries.Select(e => e.FullName).ShouldBe(["Mine.esp"]);
    }

    [Fact]
    public void SwitchingOffBlanksTheRuleFilesTakenInButNothingOutsideTheExport()
    {
        using var tree = new TempTree();
        var session = Session(tree);
        tree.File("escape.ini", "outside");
        tree.File("rooted.ini", "outside");
        session.Do([new IgnoreRuleFiles(["Heavy_KID.ini", "SKSE\\Plugins\\a.ini", "../escape.ini", "sub/../../escape.ini", tree.Path("rooted.ini")])]);

        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Mine", zip: false, switchOff: true);

        result.Files.ShouldBe(["Mine.esp", "Heavy_KID.ini", "SKSE/Plugins/a.ini"]);
        new FileInfo(tree.Path("out/SKSE/Plugins/a.ini")).Length.ShouldBe(0);
        File.ReadAllText(tree.Path("escape.ini")).ShouldBe("outside");
        File.ReadAllText(tree.Path("rooted.ini")).ShouldBe("outside");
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
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
        return session;
    }
}
