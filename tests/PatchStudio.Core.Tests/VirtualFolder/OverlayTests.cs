// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.VirtualFolder;
using Shouldly;

namespace PatchStudio.Core.Tests.VirtualFolder;

/// <summary>A virtual folder over files on disk: what it shows, and that nothing done in it reaches them.</summary>
public sealed class OverlayTests : IDisposable
{
    private readonly TempTree _tree = new();
    private readonly Overlay _overlay;

    public OverlayTests() => _overlay = Over(("Textures/Armor/a.dds", "ModA/a.dds"), ("textures/b.dds", "ModB/b.dds"), ("Plugin.esp", "ModA/plugin"));

    public void Dispose() => _tree.Dispose();

    [Theory]
    [InlineData("Textures/Armor/a.dds")]
    [InlineData("TEXTURES/armor/A.DDS")]
    [InlineData("textures\\Armor\\a.dds")]
    [InlineData("\\textures/Armor\\a.dds")]
    public void AFileIsFoundInAnyCaseAndByAWindowsPath(string path) => Text(path).ShouldBe("ModA/a.dds");

    [Theory]
    [InlineData("textures/none.dds")]
    [InlineData("plugin.esp/a.dds")]
    [InlineData("textures/../plugin.esp")]
    public void APathNothingHasIsNotFound(string path) => _overlay.Find(_overlay.Root, path).ShouldBeNull();

    [Fact]
    public void FoldersOfTwoModsInDifferentCaseAreOneFolder()
    {
        _overlay.List(_overlay.Root).Select(e => e.Name).ShouldBe(["Textures", "Plugin.esp"], ignoreOrder: true);
        _overlay.List(At("textures")).Select(e => (e.Name, e.IsFolder)).ShouldBe([("Armor", true), ("b.dds", false)], ignoreOrder: true);
    }

    [Theory]
    [InlineData("meshes", "meshes/a.nif")]
    [InlineData("meshes/a.nif", "meshes")]
    public void AFolderWinsOverAFileOfTheSamePath(string first, string second)
    {
        var overlay = Over((first, "one"), (second, "two"));

        overlay.Find(overlay.Root, "meshes")!.IsFolder.ShouldBeTrue();
        overlay.Find(overlay.Root, "meshes/a.nif").ShouldNotBeNull();
        Nothing(overlay);
    }

    [Fact]
    public void AFileWrittenOverInPlaceLeavesTheFileOnDiskAndIsReadBackByWhoHadItOpen()
    {
        using var reader = _overlay.Open(At("plugin.esp"));
        Read(reader).ShouldBe("ModA/plugin");

        using (var writer = _overlay.Open(At("plugin.esp")))
        {
            writer.Write("XX"u8, 1);
        }

        Read(reader).ShouldBe("MXXA/plugin");
        File.ReadAllText(_tree.Path("ModA/plugin")).ShouldBe("ModA/plugin");
        Written().ShouldBe([("Plugin.esp", "MXXA/plugin")]);
        _overlay.Changes().Deleted.ShouldBeEmpty();
    }

    [Fact]
    public void AFileOpenedButOnlyReadIsNotWritten()
    {
        using var file = _overlay.Open(At("plugin.esp"));
        Read(file);

        Nothing(_overlay);
    }

    [Fact]
    public void AFileEmptiedAndWrittenAgainHoldsOnlyWhatWasWritten()
    {
        Write("plugin.esp", "new");

        Text("plugin.esp").ShouldBe("new");
        File.ReadAllText(_tree.Path("ModA/plugin")).ShouldBe("ModA/plugin");
    }

    [Theory]
    [InlineData(3, "Mod")]
    [InlineData(13, "ModA/plugin\0\0")]
    public void AFileCutShortOrExtendedKeepsTheRestOfItsContent(int length, string content)
    {
        using var file = _overlay.Open(At("plugin.esp"));

        file.SetLength(length);

        Read(file).ShouldBe(content);
        At("plugin.esp").Stamp()!.Value.Size.ShouldBe(length);
        new FileInfo(_tree.Path("ModA/plugin")).Length.ShouldBe(11);
    }

    [Fact]
    public void AFileOnDiskThatCannotBeWrittenIsStillWrittenInTheFolder()
    {
        var real = new FileInfo(_tree.Path("ModA/plugin")) { IsReadOnly = true };
        using (var file = _overlay.Open(At("plugin.esp")))
        {
            file.Write("XX"u8, 0);
        }

        real.Refresh();
        real.IsReadOnly.ShouldBeTrue();
        real.IsReadOnly = false;
        Text("plugin.esp").ShouldBe("XXdA/plugin");
    }

    [Fact]
    public void AFilesSizeAndTimeAreThoseOnDiskAndItsTimeCanBeSetWithoutWritingIt()
    {
        var (time, later) = (new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), new DateTime(2021, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(_tree.Path("ModA/plugin"), time);
        At("plugin.esp").Stamp().ShouldBe((11, time));

        At("plugin.esp").SetWritten(later);

        At("plugin.esp").Stamp().ShouldBe((11, later));
        File.GetLastWriteTimeUtc(_tree.Path("ModA/plugin")).ShouldBe(time);
        Nothing(_overlay);
    }

    [Fact]
    public void AFileGoneFromDiskHasNoStampAndCannotBeOpened()
    {
        File.Delete(_tree.Path("ModA/plugin"));

        At("plugin.esp").Stamp().ShouldBeNull();
        Should.Throw<FileNotFoundException>(() => _overlay.Open(At("plugin.esp")));
    }

    [Fact]
    public void AFileOpenedTwiceHasItsFileOnDiskOpenOnceUntilTheLastLetsGo()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "open files are counted through /proc");
        var real = _tree.Path("ModA/plugin");
        int Held() => Directory.GetFiles("/proc/self/fd").Count(fd => new FileInfo(fd).LinkTarget == real);

        var first = _overlay.Open(At("plugin.esp"));
        var second = _overlay.Open(At("plugin.esp"));
        Held().ShouldBe(1);

        first.Dispose();
        Held().ShouldBe(1);
        var buffer = new byte[16];
        Encoding.UTF8.GetString(buffer, 0, second.Read(buffer, 0)).ShouldBe("ModA/plugin");

        second.Release();
        Held().ShouldBe(0);
        second.Read(buffer, 0).ShouldBe(11);
        second.Dispose();
        Held().ShouldBe(0);
    }

    [Fact]
    public void AFolderMadeByAPathMakesTheFoldersMissingAboveItButNotInAFile()
    {
        _overlay.CreateFolder(_overlay.Root, "MCM\\Config\\Mod", out var made).ShouldBe(Outcome.Done);
        _overlay.Find(_overlay.Root, "mcm/config/mod").ShouldBe(made);

        _overlay.CreateFolder(_overlay.Root, "mcm\\CONFIG\\Other", out _).ShouldBe(Outcome.Done);
        _overlay.List(_overlay.Find(_overlay.Root, "MCM/Config")!).Select(e => e.Name).ShouldBe(["Mod", "Other"], ignoreOrder: true);
        _overlay.CreateFolder(_overlay.Root, "MCM\\Config\\Mod", out _).ShouldBe(Outcome.Exists);
        _overlay.CreateFolder(_overlay.Root, "Textures\\Armor\\a.dds\\In\\Deep", out _).ShouldBe(Outcome.NotAFolder);
    }

    [Fact]
    public void AFileMadeUnderAWindowsPathIsInThatFolder()
    {
        _overlay.CreateFolder(_overlay.Root, "SKSE", out _).ShouldBe(Outcome.Done);
        _overlay.CreateFolder(_overlay.Root, "skse\\Plugins", out _).ShouldBe(Outcome.Done);
        _overlay.CreateFile(_overlay.Root, "SKSE\\plugins\\x.ini", out var made).ShouldBe(Outcome.Done);

        made!.Parent.ShouldBe(At("SKSE/Plugins"));
        Write("skse/plugins/x.ini", "hello");
        Written().ShouldBe([("SKSE/Plugins/x.ini", "hello")]);
    }

    [Theory]
    [InlineData("PLUGIN.esp", Outcome.Exists)]
    [InlineData("plugin.esp/a", Outcome.NotAFolder)]
    [InlineData("", Outcome.Invalid)]
    [InlineData("..", Outcome.Invalid)]
    [InlineData("a\0b", Outcome.Invalid)]
    public void AFileOrFolderThatCannotBeMadeSaysWhy(string path, Outcome outcome)
    {
        _overlay.CreateFile(_overlay.Root, path, out var made).ShouldBe(outcome);
        made.ShouldBeNull();
        _overlay.CreateFolder(_overlay.Root, path, out _).ShouldBe(outcome);
    }

    [Fact]
    public void AFileIsNotMadeInAFolderThatIsNotThere()
    {
        _overlay.CreateFile(_overlay.Root, "none/a", out _).ShouldBe(Outcome.NotFound);
        _overlay.Find(_overlay.Root, "none").ShouldBeNull();
    }

    [Fact]
    public void ADeletedFileIsGoneFromTheFolderStaysOnDiskAndIsListed()
    {
        using var open = _overlay.Open(At("textures/b.dds"));

        _overlay.DeleteFile(At("textures"), "B.dds").ShouldBe(Outcome.Done);

        _overlay.Find(_overlay.Root, "textures/b.dds").ShouldBeNull();
        Read(open).ShouldBe("ModB/b.dds");
        File.Exists(_tree.Path("ModB/b.dds")).ShouldBeTrue();
        _overlay.Changes().Deleted.ShouldBe(["Textures/b.dds"]);
        _overlay.Changes().Written.ShouldBeEmpty();
    }

    [Fact]
    public void AFileDeletedAndMadeAgainIsWrittenNotDeleted()
    {
        _overlay.DeleteFile(_overlay.Root, "Plugin.esp");
        _overlay.CreateFile(_overlay.Root, "plugin.ESP", out _).ShouldBe(Outcome.Done);

        Written().ShouldBe([("plugin.ESP", "")]);
        _overlay.Changes().Deleted.ShouldBeEmpty();
    }

    [Fact]
    public void AFileMadeAndDeletedAgainLeavesNoTrace()
    {
        _overlay.CreateFile(_overlay.Root, "temp", out _);
        _overlay.DeleteFile(_overlay.Root, "temp").ShouldBe(Outcome.Done);

        Nothing(_overlay);
    }

    [Fact]
    public void OnlyAnEmptyFolderIsDeletedAndOnlyAsAFolder()
    {
        _overlay.DeleteFolder(_overlay.Root, "textures").ShouldBe(Outcome.NotEmpty);
        _overlay.DeleteFile(_overlay.Root, "textures").ShouldBe(Outcome.IsAFolder);
        _overlay.DeleteFolder(_overlay.Root, "plugin.esp").ShouldBe(Outcome.NotAFolder);
        _overlay.DeleteFile(_overlay.Root, "none").ShouldBe(Outcome.NotFound);

        _overlay.DeleteFile(_overlay.Root, "textures/armor/a.dds").ShouldBe(Outcome.Done);
        var armor = At("textures/armor");
        _overlay.DeleteFolder(_overlay.Root, "textures/armor").ShouldBe(Outcome.Done);

        _overlay.CreateFile(armor, "late.dds", out _).ShouldBe(Outcome.NotFound);
        _overlay.Changes().Deleted.ShouldBe(["Textures/Armor/a.dds"]);
    }

    [Fact]
    public void AFileSavedBesideAndMovedOverTheOldOneReplacesIt()
    {
        _overlay.CreateFile(_overlay.Root, "plugin.tmp", out _);
        Write("plugin.tmp", "saved");
        Move("plugin.tmp", _overlay.Root, "Plugin.esp", replace: false).ShouldBe(Outcome.Exists);

        Move("plugin.tmp", _overlay.Root, "Plugin.esp").ShouldBe(Outcome.Done);

        Text("plugin.esp").ShouldBe("saved");
        Written().ShouldBe([("Plugin.esp", "saved")]);
        _overlay.Changes().Deleted.ShouldBeEmpty();
        File.ReadAllText(_tree.Path("ModA/plugin")).ShouldBe("ModA/plugin");
    }

    [Fact]
    public void AMovedFileIsWrittenWhereItWentAndDeletedWhereItWas()
    {
        Move("plugin.esp", At("textures"), "backup.esp").ShouldBe(Outcome.Done);

        Written().ShouldBe([("Textures/backup.esp", "ModA/plugin")]);
        _overlay.Changes().Deleted.ShouldBe(["Plugin.esp"]);

        Move("textures/backup.esp", _overlay.Root, "Plugin.esp").ShouldBe(Outcome.Done);
        Nothing(_overlay);
    }

    [Fact]
    public void AFileWhoseNameOnlyChangesCaseIsNeitherWrittenNorDeleted()
    {
        Move("plugin.esp", _overlay.Root, "PLUGIN.ESP", replace: false).ShouldBe(Outcome.Done);

        At("plugin.esp").Name.ShouldBe("PLUGIN.ESP");
        Nothing(_overlay);
    }

    [Fact]
    public void AMovedFolderTakesItsFilesWithIt()
    {
        Move("textures", _overlay.Root, "old").ShouldBe(Outcome.Done);

        Written().ShouldBe([("old/Armor/a.dds", "ModA/a.dds"), ("old/b.dds", "ModB/b.dds")], ignoreOrder: true);
        _overlay.Changes().Deleted.ShouldBe(["Textures/Armor/a.dds", "Textures/b.dds"]);
    }

    [Fact]
    public void AMoveThatCannotBeMadeSaysWhyAndChangesNothing()
    {
        Move("textures", At("textures/armor"), "in").ShouldBe(Outcome.Invalid);
        Move("textures", At("textures"), "in").ShouldBe(Outcome.Invalid);
        Move("none", _overlay.Root, "some").ShouldBe(Outcome.NotFound);
        Move("plugin.esp", _overlay.Root, "textures").ShouldBe(Outcome.IsAFolder);
        Move("textures/armor", _overlay.Root, "plugin.esp").ShouldBe(Outcome.NotAFolder);
        _overlay.CreateFolder(_overlay.Root, "new", out _);
        Move("new", _overlay.Root, "textures").ShouldBe(Outcome.NotEmpty);

        Nothing(_overlay);
    }

    [Fact]
    public void ManyThreadsWritingOneFileForTheFirstTimeLoseNothing()
    {
        for (var round = 0; round < 20; round++)
        {
            var overlay = Over(("a", "long " + new string('.', 200)));
            var file = overlay.Find(overlay.Root, "a")!;
            Parallel.For(0, 64, new ParallelOptions { MaxDegreeOfParallelism = 16 }, i =>
            {
                using var open = overlay.Open(file);
                open.Read(new byte[16], 0).ShouldBe(16);
                open.Write([(byte)('0' + (i % 10))], i);
            });

            using var after = overlay.Open(file);
            Read(after).ShouldBe(string.Concat(Enumerable.Range(0, 64).Select(i => i % 10)) + new string('.', 200 + 5 - 64));
        }
    }

    [Fact]
    public void ManyThreadsMakingMovingAndDeletingLeaveTheFolderWhole()
    {
        Parallel.For(0, 400, i =>
        {
            _overlay.CreateFile(_overlay.Root, $"f{i}", out _).ShouldBe(Outcome.Done);
            Move($"f{i}", At("textures"), $"g{i}").ShouldBe(Outcome.Done);
            _ = _overlay.List(At("textures"));
            if (i % 2 == 0)
            {
                _overlay.DeleteFile(_overlay.Root, $"textures/g{i}").ShouldBe(Outcome.Done);
            }
        });

        _overlay.Changes().Written.Keys.ShouldBe(Enumerable.Range(0, 400).Where(i => i % 2 == 1).Select(i => $"Textures/g{i}"), ignoreOrder: true);
        _overlay.Changes().Deleted.ShouldBeEmpty();
    }

    // each file on disk holds its own path there
    private Overlay Over(params (string Path, string Real)[] files) =>
        new(files.Select(f => (f.Path, new FolderFile(_tree.File(f.Real, f.Real)))).ToList(), _tree.Dir($"copies-{Guid.NewGuid():N}"));

    private Entry At(string path) => _overlay.Find(_overlay.Root, path).ShouldNotBeNull();

    private Outcome Move(string path, Entry to, string name, bool replace = true) => _overlay.Rename(_overlay.Root, path, to, name, replace);

    private void Write(string path, string text)
    {
        using var file = _overlay.Open(At(path));
        file.SetLength(0);
        file.Write(Encoding.UTF8.GetBytes(text), 0);
    }

    private string Text(string path)
    {
        using var file = _overlay.Open(At(path));
        return Read(file);
    }

    private static string Read(OpenFile file)
    {
        var buffer = new byte[8192];
        return Encoding.UTF8.GetString(buffer, 0, file.Read(buffer, 0));
    }

    private List<(string Path, string Text)> Written() => [.. _overlay.Changes().Written.Select(w => (w.Key, Shared(w.Value.Real)))];

    // as read while the virtual folder still has it open, which Windows allows only to who shares writing
    private static string Shared(string path)
    {
        using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        return reader.ReadToEnd();
    }

    private static void Nothing(Overlay overlay)
    {
        overlay.Changes().Written.ShouldBeEmpty();
        overlay.Changes().Deleted.ShouldBeEmpty();
    }
}
