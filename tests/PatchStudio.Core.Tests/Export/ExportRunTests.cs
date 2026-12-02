// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Runtime.Versioning;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers;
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
        Directory.GetFiles(output).Select(Path.GetFileName).Order(StringComparer.Ordinal).ShouldBe([ExportRun.Manifest, "New.esp", "keep.txt", "meta.ini"]);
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
        files.Select(f => f.Path).ShouldBe(["meta.ini", "Mine.esp"]);
        var plugin = files[1];
        plugin.Size.ShouldBeGreaterThan(0);
        plugin.Text.ShouldBeNull();
        files[0].Text.ShouldBe(MetaText());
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
        archive.Entries.Select(e => e.FullName).ShouldBe(["Mine.esp", "meta.ini"]);
        using var meta = new StreamReader(archive.GetEntry("meta.ini")!.Open());
        meta.ReadToEnd().ShouldBe(MetaText());
    }

    [Fact]
    public void AFolderExportWritesAModOrganizerMetaIniOnceAndNeverReplacesOrRemovesIt()
    {
        using var tree = new TempTree();
        var session = Session(tree);
        var output = tree.Path("out");

        ExportRun.Write(session, ExportFormat.Plugin, output, "Mine", zip: false).Files.ShouldBe(["Mine.esp", "meta.ini"]);

        File.ReadAllText(Path.Combine(output, "meta.ini")).ShouldBe(MetaText());
        ExportedMods.Listed(output).ShouldBe(["Mine.esp"]);
        var read = MetaIni.Read("Mine", output);
        read.Version.ShouldBe(Today());
        read.NexusId.ShouldBeNull();
        File.WriteAllText(Path.Combine(output, "meta.ini"), "[General]\nversion=edited\n");
        ExportRun.Write(session, ExportFormat.Plugin, output, "Other", zip: false).Files.ShouldBe(["Other.esp"]);
        File.ReadAllText(Path.Combine(output, "meta.ini")).ShouldBe("[General]\nversion=edited\n");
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

        result.Files.ShouldBe(["Mine.esp", "Heavy_KID.ini", "SKSE/Plugins/a.ini", "meta.ini"]);
        new FileInfo(tree.Path("out/SKSE/Plugins/a.ini")).Length.ShouldBe(0);
        File.ReadAllText(tree.Path("escape.ini")).ShouldBe("outside");
        File.ReadAllText(tree.Path("rooted.ini")).ShouldBe("outside");
    }

    [Fact]
    public void WhatAWriterWroteBeforeItFailedIsNeitherPlacedNorZippedAndTheLastGoodCopyStays()
    {
        using var tree = new TempTree();
        var writer = new Scripted("cfg", ["Partial.ini"], "good");
        var session = Session(tree, writer);
        var output = tree.Path("out");
        ExportRun.Write(session, ExportFormat.PatcherConfig, output, "Out", zip: false).Problems.ShouldBeEmpty();
        (writer.Contents, writer.Fails) = ("partial", true);
        writer.Names = ["Partial.ini", "New.ini"];

        var folder = ExportRun.Write(session, ExportFormat.PatcherConfig, output, "Out", zip: false);
        var zipped = ExportRun.Write(session, ExportFormat.PatcherConfig, tree.Path("zip"), "Out", zip: true);

        folder.Problems.ShouldHaveSingleItem().ShouldBeOfType<WriterFailed>();
        folder.Complete.ShouldBeFalse();
        File.ReadAllText(Path.Combine(output, "Partial.ini")).ShouldBe("good");
        File.Exists(Path.Combine(output, "New.ini")).ShouldBeFalse();
        ExportedMods.Listed(output).ShouldBe(["Partial.ini"]);
        zipped.Problems.ShouldHaveSingleItem().ShouldBeOfType<WriterFailed>();
        using var archive = ZipFile.OpenRead(tree.Path("zip/Out.zip"));
        archive.Entries.ShouldBeEmpty();
    }

    // a folder made read-only fails placing on Linux, where the tests run
    [Fact]
    [SupportedOSPlatform("linux")]
    public void PlacingThatFailsPartWayStillListsWhatItHadPlacedSoALaterExportCanReplaceIt()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "read-only folders are a Linux test here");
        using var tree = new TempTree();
        var writer = new Scripted("cfg", ["a.ini", "locked/b.ini"], "first");
        var session = Session(tree, writer);
        var output = tree.Path("out");
        ExportRun.Write(session, ExportFormat.PatcherConfig, output, "Out", zip: false).Problems.ShouldBeEmpty();
        writer.Names = ["a2.ini", "locked/b.ini"];
        var locked = Path.Combine(output, "locked");
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Should.Throw<UnauthorizedAccessException>(() => ExportRun.Write(session, ExportFormat.PatcherConfig, output, "Out", zip: false));
        }
        finally
        {
            File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        File.ReadAllText(Path.Combine(output, "a2.ini")).ShouldBe("first");
        ExportedMods.Listed(output).ShouldBe(["a.ini", "a2.ini", "locked/b.ini"], ignoreOrder: true);
        writer.Names = ["a2.ini"];
        ExportRun.Write(session, ExportFormat.PatcherConfig, output, "Out", zip: false).Problems.ShouldBeEmpty();
        ExportedMods.Listed(output).ShouldBe(["a2.ini"]);
    }

    [Fact]
    public void AZipThatFailsPartWayLeavesTheLastGoodArchiveAndNoTemporaryOne()
    {
        using var tree = new TempTree();
        var writer = new Scripted("cfg", ["a.ini"], "good");
        var session = Session(tree, writer);
        var folder = tree.Path("zip");
        ExportRun.Write(session, ExportFormat.PatcherConfig, folder, "Out", zip: true).Problems.ShouldBeEmpty();
        (writer.Contents, writer.Unwritten) = ("new", ["missing.ini"]);

        Should.Throw<FileNotFoundException>(() => ExportRun.Write(session, ExportFormat.PatcherConfig, folder, "Out", zip: true));

        using (var archive = ZipFile.OpenRead(Path.Combine(folder, "Out.zip")))
        {
            archive.Entries.Select(e => e.FullName).ShouldBe(["a.ini", "meta.ini"]);
            var entry = archive.GetEntry("a.ini")!;
            using var text = new StreamReader(entry.Open());
            text.ReadToEnd().ShouldBe("good");
        }
        Directory.GetFiles(folder).Select(Path.GetFileName).ShouldBe(["Out.zip", ExportRun.Manifest], ignoreOrder: true);
    }

    [Fact]
    public void AModManagersOwnNotesInAModItJustMadeDoNotMakeTheFolderSomeoneElses()
    {
        using var tree = new TempTree();
        var session = Session(tree);
        var made = tree.Path("made");
        tree.File("made/meta.ini", "[General]\n");
        tree.File("made/.mm_overwrite_log.txt", "");

        ExportedMods.Foreign(made).ShouldBeFalse();
        var result = ExportRun.Write(session, ExportFormat.Plugin, made, "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp"]);
        File.ReadAllText(Path.Combine(made, "meta.ini")).ShouldBe("[General]\n");
        File.Exists(Path.Combine(made, "Out.esp")).ShouldBeTrue();
        tree.File("deeper/textures/meta.ini", "theirs");
        ExportedMods.Foreign(tree.Path("deeper")).ShouldBeTrue();
        tree.File("mod/meta.ini", "");
        tree.File("mod/Their.esp", "theirs");
        ExportedMods.Foreign(tree.Path("mod")).ShouldBeTrue();
    }

    [Fact]
    public void WhatAStoppedExportLeftHalfWrittenIsRemovedAndNeverMakesAFolderSomeoneElses()
    {
        using var tree = new TempTree();
        var session = Session(tree);
        var leftover = $".Out.esp.{Guid.NewGuid():N}.partial";
        var first = tree.Path("first");
        tree.File($"first/SKSE/Plugins/.x.ini.{Guid.NewGuid():N}.partial", "half");
        var marked = tree.Path("marked");
        ExportRun.Write(session, ExportFormat.Plugin, marked, "Out", zip: false).Problems.ShouldBeEmpty();
        tree.File($"marked/{leftover}", "half");
        tree.File("marked/.notes.partial", "mine");

        ExportedMods.Foreign(first).ShouldBeFalse();
        ExportRun.Write(session, ExportFormat.Plugin, first, "Out", zip: false).Problems.ShouldBeEmpty();
        ExportRun.Write(session, ExportFormat.Plugin, marked, "Out", zip: false).Problems.ShouldBeEmpty();

        Directory.EnumerateFiles(first, "*.partial", SearchOption.AllDirectories).ShouldBeEmpty();
        File.Exists(Path.Combine(marked, leftover)).ShouldBeFalse();
        File.ReadAllText(Path.Combine(marked, ".notes.partial")).ShouldBe("mine");
        tree.File("theirs/.notes.partial", "theirs");
        ExportedMods.Foreign(tree.Path("theirs")).ShouldBeTrue();
    }

    private static string Today() => DateTime.Now.ToString("yyyy.MM.dd", System.Globalization.CultureInfo.InvariantCulture);

    private static string MetaText() =>
        $"[General]{Environment.NewLine}gameName=SkyrimSE{Environment.NewLine}modid=0{Environment.NewLine}version={Today()}{Environment.NewLine}comments=Made with PatchStudio{Environment.NewLine}";

    // a config writer writing the named files with the given text, then failing when asked to
    private sealed class Scripted(string id, string[] names, string contents) : IWriter
    {
        public string[] Names { get; set; } = names;

        public string Contents { get; set; } = contents;

        public bool Fails { get; set; }

        // reported as written but never written
        public string[] Unwritten { get; set; } = [];

        public WriterInfo Info { get; } = new(id, id);

        public bool CanExpress(Edit edit, IRecordContext target) => true;

        public WriteResult Write(WriteRequest request)
        {
            foreach (var name in Names)
            {
                var path = Path.Combine(request.OutputDirectory, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, Contents);
            }
            return Fails ? throw new IOException("disk full") : new WriteResult([.. Names, .. Unwritten], []);
        }
    }

    private static ProjectSession Session(TempTree tree, IWriter writer)
    {
        var session = Session(tree, [new FakePatcher("p", [], writers: [writer])]);
        session.ChooseFormat(new EditType(EditType.Name, "Armor"), writer.Info.Id);
        return session;
    }

    private static ProjectSession Session(TempTree tree) => Session(tree, []);

    private static ProjectSession Session(TempTree tree, IReadOnlyList<Contract.IPatcher> patchers)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var session = new ProjectSession(data, new Project(Guid.Empty, []), patchers);
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
        return session;
    }
}
