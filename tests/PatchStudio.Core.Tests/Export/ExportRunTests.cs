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
        Write(session, output, "Old", false);
        tree.File("out/keep.txt", "mine");
        tree.File("escape.txt", "outside");
        File.AppendAllLines(Path.Combine(output, ExportRun.Manifest), ["../escape.txt", "keep.txt.missing"]);

        var result = Write(session, output, "New", false);

        result.Files.ShouldBe(["New.esp"]);
        Directory.GetFiles(output).Select(Path.GetFileName).Order(StringComparer.Ordinal).ShouldBe([ExportRun.Manifest, "New.esp", "keep.txt", "meta.ini"]);
        File.Exists(tree.Path("escape.txt")).ShouldBeTrue();
        ExportedMods.Listed(output).ShouldBe(["New.esp"]);
    }

    [Fact]
    public void PreviewsWhatAnExportWouldWriteWithoutKeepingIt()
    {
        using var tree = new TempTree();
        var session = Session(tree);

        session.Rename("Mine");
        var (files, result) = ExportPreview.Of(session, ExportFormat.Plugin);

        result.Problems.ShouldBeEmpty();
        files.Select(f => f.Path).ShouldBe(["meta.ini", "Mine.esp"]);
        var plugin = files[1];
        plugin.Size.ShouldBeGreaterThan(0);
        plugin.Text.ShouldBeNull();
        files[0].Text.ShouldBe(MetaText());
    }

    [Fact]
    public void NamesAFileCannotHoldAreWrittenWithUnderscores()
    {
        using var tree = new TempTree();
        var session = Session(tree);
        session.Rename("MO2 / P");

        var folder = Write(session, tree.Path("out"), "MO2 / P", false);
        var zipped = Write(session, tree.Path("zip"), "What? A: patch", true);

        folder.Problems.ShouldBeEmpty();
        folder.Files.ShouldBe(["MO2 _ P.esp", "meta.ini"]);
        zipped.Files.ShouldBe(["What_ A_ patch.zip"]);
        File.Exists(tree.Path("out/MO2 _ P.esp")).ShouldBeTrue();
    }

    [Fact]
    public void WritesTheExportIntoOneArchiveAtItsPathAndNothingBeside()
    {
        using var tree = new TempTree();
        var session = Session(tree);

        var result = Write(session, tree.Path("out"), "Mine", true);

        result.Files.ShouldBe(["Mine.zip"]);
        Directory.GetFiles(tree.Path("out")).Select(Path.GetFileName).ShouldBe(["Mine.zip"]);
        using var archive = ZipFile.OpenRead(tree.Path("out/Mine.zip"));
        archive.Entries.Select(e => e.FullName).ShouldBe(["Mine.esp", "meta.ini", ExportedMods.Marker]);
        using var meta = new StreamReader(archive.GetEntry("meta.ini")!.Open());
        meta.ReadToEnd().ShouldBe(MetaText());
    }

    [Fact]
    public void AFolderExportWritesAModOrganizerMetaIniOnceAndNeverReplacesOrRemovesIt()
    {
        using var tree = new TempTree();
        var session = Session(tree);
        var output = tree.Path("out");

        Write(session, output, "Mine", false).Files.ShouldBe(["Mine.esp", "meta.ini"]);

        File.ReadAllText(Path.Combine(output, "meta.ini")).ShouldBe(MetaText());
        ExportedMods.Listed(output).ShouldBe(["Mine.esp"]);
        var read = MetaIni.Read("Mine", output);
        read.Version.ShouldBe(Today());
        read.NexusId.ShouldBeNull();
        File.WriteAllText(Path.Combine(output, "meta.ini"), "[General]\nversion=edited\n");
        Write(session, output, "Other", false).Files.ShouldBe(["Other.esp"]);
        File.ReadAllText(Path.Combine(output, "meta.ini")).ShouldBe("[General]\nversion=edited\n");
    }

    [Fact]
    public void WhatAWriterWroteBeforeItFailedIsNeitherPlacedNorZippedAndTheLastGoodCopyStays()
    {
        using var tree = new TempTree();
        var writer = new Scripted("cfg", ["Partial.ini"], "good");
        var session = Session(tree, writer);
        var output = tree.Path("out");
        Write(session, output, "Out", false).Problems.ShouldBeEmpty();
        (writer.Contents, writer.Fails) = ("partial", true);
        writer.Names = ["Partial.ini", "New.ini"];

        var folder = Write(session, output, "Out", false);
        var zipped = Write(session, tree.Path("zip"), "Out", true);

        folder.Problems.ShouldHaveSingleItem().ShouldBeOfType<WriterFailed>();
        folder.Complete.ShouldBeFalse();
        File.ReadAllText(Path.Combine(output, "Partial.ini")).ShouldBe("good");
        File.Exists(Path.Combine(output, "New.ini")).ShouldBeFalse();
        ExportedMods.Listed(output).ShouldBe(["Partial.ini"]);
        zipped.Problems.ShouldHaveSingleItem().ShouldBeOfType<WriterFailed>();
        using var archive = ZipFile.OpenRead(tree.Path("zip/Out.zip"));
        archive.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void AnArchiveExportWhoseWriterFailsLeavesTheLastGoodArchive()
    {
        using var tree = new TempTree();
        var writer = new Scripted("cfg", ["a.ini"], "good");
        var session = Session(tree, writer);
        Write(session, tree.Path("zip"), "Out", true).Files.ShouldBe(["Out.zip"]);
        var before = File.ReadAllBytes(tree.Path("zip/Out.zip"));
        writer.Fails = true;

        var result = Write(session, tree.Path("zip"), "Out", true);

        result.Complete.ShouldBeFalse();
        result.Files.ShouldBeEmpty();
        result.Problems.ShouldHaveSingleItem().ShouldBeOfType<WriterFailed>();
        File.ReadAllBytes(tree.Path("zip/Out.zip")).ShouldBe(before);
        Directory.GetFiles(tree.Path("zip")).Select(Path.GetFileName).ShouldBe(["Out.zip"]);
    }

    [Fact]
    public void AnArchiveExportALayersFileIsGoneFromLeavesTheLastGoodArchive()
    {
        using var tree = new TempTree();
        var archive = tree.File("Out.zip", "the last good one");
        var output = new OutputFiles();
        output.WriteText("a.ini", "text");
        output.Add(new LayerFiles(new Dictionary<string, LayerFile> { ["b.ini"] = new(1, DateTime.UnixEpoch, "") }, new Watched(() => { })));

        var result = new ExportArchive(archive).Place(new ExportResult(["a.ini", "b.ini"], []), output, Project.New("Out", null));

        result.Problems.ShouldBe([new LayerFileGone("b.ini")]);
        result.Complete.ShouldBeFalse();
        result.Files.ShouldBeEmpty();
        File.ReadAllText(archive).ShouldBe("the last good one");
    }

    [Fact]
    public void AFolderExportListsWhatItIsAboutToWriteBeforeItWritesAnyOfIt()
    {
        using var tree = new TempTree();
        var folder = tree.Path("out");
        tree.File("out/old.ini", "");
        tree.File("out/theirs.ini", "theirs");
        tree.File($"out/{ExportedMods.Marker}", "old.ini\n");
        IReadOnlySet<string> listed = new HashSet<string>();
        var output = new OutputFiles();
        output.WriteText("theirs.ini", "");
        output.WriteText("z.ini", "");
        output.Add(new LayerFiles(new Dictionary<string, LayerFile> { ["b.ini"] = new(1, DateTime.UnixEpoch, "") }, new Watched(() => listed = ExportedMods.Listed(folder))));

        var result = new ExportFolder(folder).Place(new ExportResult(["b.ini", "theirs.ini", "z.ini"], []), output, Project.New("Out", null));

        listed.ShouldBe(["old.ini", "b.ini", "z.ini"], ignoreOrder: true);
        result.Files.ShouldBe(["z.ini"]);
        ExportedMods.Listed(folder).ShouldBe(["old.ini", "z.ini"], ignoreOrder: true);
        File.ReadAllText(tree.Path("out/theirs.ini")).ShouldBe("theirs");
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
        Write(session, output, "Out", false).Problems.ShouldBeEmpty();
        writer.Names = ["a2.ini", "locked/b.ini"];
        var locked = Path.Combine(output, "locked");
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Should.Throw<UnauthorizedAccessException>(() => Write(session, output, "Out", false));
        }
        finally
        {
            File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        File.ReadAllText(Path.Combine(output, "a2.ini")).ShouldBe("first");
        ExportedMods.Listed(output).ShouldBe(["a.ini", "a2.ini", "locked/b.ini"], ignoreOrder: true);
        writer.Names = ["a2.ini"];
        Write(session, output, "Out", false).Problems.ShouldBeEmpty();
        ExportedMods.Listed(output).ShouldBe(["a2.ini"]);
    }

    [Fact]
    public void AZipThatFailsPartWayLeavesTheLastGoodArchiveAndNoTemporaryOne()
    {
        using var tree = new TempTree();
        var writer = new Scripted("cfg", ["a.ini"], "good");
        var session = Session(tree, writer);
        var folder = tree.Path("zip");
        Write(session, folder, "Out", true).Problems.ShouldBeEmpty();
        (writer.Contents, writer.Unwritten) = ("new", ["missing.ini"]);

        Should.Throw<FileNotFoundException>(() => Write(session, folder, "Out", true));

        using (var archive = ZipFile.OpenRead(Path.Combine(folder, "Out.zip")))
        {
            archive.Entries.Select(e => e.FullName).ShouldBe(["a.ini", "meta.ini", ExportedMods.Marker]);
            var entry = archive.GetEntry("a.ini")!;
            using var text = new StreamReader(entry.Open());
            text.ReadToEnd().ShouldBe("good");
        }
        Directory.GetFiles(folder).Select(Path.GetFileName).ShouldBe(["Out.zip"]);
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
        var result = Write(session, made, "Out", false);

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
        Write(session, marked, "Out", false).Problems.ShouldBeEmpty();
        tree.File($"marked/{leftover}", "half");
        tree.File("marked/.notes.partial", "mine");

        ExportedMods.Foreign(first).ShouldBeFalse();
        Write(session, first, "Out", false).Problems.ShouldBeEmpty();
        Write(session, marked, "Out", false).Problems.ShouldBeEmpty();

        Directory.EnumerateFiles(first, "*.partial", SearchOption.AllDirectories).ShouldBeEmpty();
        File.Exists(Path.Combine(marked, leftover)).ShouldBeFalse();
        File.ReadAllText(Path.Combine(marked, ".notes.partial")).ShouldBe("mine");
        tree.File("theirs/.notes.partial", "theirs");
        ExportedMods.Foreign(tree.Path("theirs")).ShouldBeTrue();
    }

    private static string Today() => DateTime.Now.ToString("yyyy.MM.dd", System.Globalization.CultureInfo.InvariantCulture);

    private static string MetaText() =>
        $"[General]{Environment.NewLine}gameName=SkyrimSE{Environment.NewLine}modid=0{Environment.NewLine}version={Today()}{Environment.NewLine}comments=Made with PatchStudio{Environment.NewLine}";

    // a layer's files that are gone, telling when one is read
    private sealed class Watched(Action read) : ILayerContent
    {
        public Result<T> Read<T>(string path, LayerFile file, Func<string, T> open)
        {
            read();
            return new LayerFileGone(path);
        }

        public IDisposable Hold() => throw new NotSupportedException();

        public IPinnedContent Pin() => throw new NotSupportedException();
    }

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
                request.Output.WriteText(name, Contents);
            }
            return Fails ? throw new IOException("disk full") : new WriteResult([.. Names, .. Unwritten], []);
        }
    }

    // the project under the name, which names its files, exported to the folder or an archive in it named for the project
    private static ExportResult Write(ProjectSession session, string folder, string name, bool zip)
    {
        session.Rename(name);
        ExportTarget target = zip ? new ExportArchive(Path.Combine(folder, FileNames.Safe(name) + ".zip")) : new ExportFolder(folder);
        return ExportRun.Write(session, ExportFormat.Plugin, target);
    }

    private static ProjectSession Session(TempTree tree, IWriter writer) => Session(tree, [new FakePatcher("p", [], writers: [writer])], writer.Info.Id);

    private static ProjectSession Session(TempTree tree) => Session(tree, [], EspWriter.Id);

    // the project's one layer targets the writer
    private static ProjectSession Session(TempTree tree, IReadOnlyList<Contract.IPatcher> patchers, string target)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var session = new ProjectSession(data, new Project("Project", null, [new RulesLayer("1", "Layer", target)], [new LayerItem("1")]), tree.Path("project"), patchers);
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
        return session;
    }
}
