// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using PatchStudio.VirtualFolder;
using Shouldly;

namespace PatchStudio.Core.Tests.VirtualFolder;

/// <summary>A virtual folder really mounted, used with the file calls any patcher makes.</summary>
public sealed class MountedFolderTests : IDisposable
{
    private static readonly string Helper = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "PatchStudio.VirtualFolder.Helper.exe" : "PatchStudio.VirtualFolder.Helper");

    private readonly TempTree _tree = new();
    private readonly MountedFolder? _mounted;

    public MountedFolderTests()
    {
        if (Mounting.Works)
        {
            _mounted = Mount(("Data/Textures/Armor/a.dds", "ModA/a.dds"), ("Data/textures/b.dds", "ModB/b.dds"), ("Data/Plugin.esp", "ModA/plugin"));
        }
    }

    private MountedFolder Mounted
    {
        get
        {
            Assert.SkipUnless(Mounting.Works, Mounting.Missing);
            return _mounted!;
        }
    }

    private string Data => Path.Combine(Mounted.Folder, "Data");

    public void Dispose()
    {
        _mounted?.Dispose();
        _tree.Dispose();
    }

    [Fact]
    public void ItTellsWhatWasReadLookedForAndListed()
    {
        var before = Mounted.Reads();
        (before.Read.Count, before.Listed.Count).ShouldBe((0, 0));
        new FileInfo(Path.Combine(Data, "Plugin.esp")).Length.ShouldBeGreaterThan(0);
        Mounted.Reads().Read.ShouldBeEmpty();

        File.ReadAllText(Path.Combine(Data, "textures/ARMOR/A.dds"));
        File.Exists(Path.Combine(Data, "textures/armor/a_n.dds")).ShouldBeFalse();
        File.Exists(Path.Combine(Data, "textures\\armor\\a_m.dds")).ShouldBeFalse();
        File.WriteAllText(Path.Combine(Data, "new.txt"), "mine");
        File.ReadAllText(Path.Combine(Data, "new.txt")).ShouldBe("mine");
        // written without its content being looked at
        File.WriteAllText(Path.Combine(Data, "Textures/b.dds"), "over");
        Directory.GetFiles(Path.Combine(Data, "Textures")).ShouldNotBeEmpty();

        var reads = Mounted.Reads();
        reads.Read.ShouldBe(["Data/Textures/Armor/a.dds"]);
        reads.Missing.ShouldContain("Data/Textures/Armor/a_n.dds", StringComparer.OrdinalIgnoreCase);
        reads.Missing.ShouldContain("Data/textures/armor/a_m.dds", StringComparer.OrdinalIgnoreCase);
        reads.Listed.ShouldBe(["Data/Textures"]);
    }

    [Fact]
    public void WhatIsReadBeforeItIsWrittenOverOrDeletedStillCounts()
    {
        File.AppendAllText(Path.Combine(Data, "Plugin.esp"), "more");
        File.ReadAllText(Path.Combine(Data, "textures/b.dds"));
        File.Delete(Path.Combine(Data, "textures/b.dds"));

        Mounted.Reads().Read.ShouldBe(["Data/Plugin.esp", "Data/Textures/b.dds"]);
    }

    [Fact]
    public void WineIsToldThatNamesAreFoundInAnyCaseWithoutAFileToSee()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Wine runs on Linux");
        File.Exists(Path.Combine(Data, "Textures/.ciopfs")).ShouldBeTrue();
        Directory.GetFileSystemEntries(Data).Select(Path.GetFileName).ShouldBe(["Plugin.esp", "Textures"], ignoreOrder: true);
        Mounted.Reads().Missing.ShouldNotContain(m => m.Contains("ciopfs"));
    }

    /// <summary>Wine takes files of one number for one file, whichever mount they are on.</summary>
    [Fact]
    public void NoFileOrFolderHasTheNumberOfOneInAnotherMount()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Wine runs on Linux");
        _tree.File("ModA/other", "");
        var there = Numbers(Data, Path.Combine(Data, "Plugin.esp"));
        using var other = MountedFolder.Mount(Helper, _tree.Dir("other mount"), _tree.Dir("other copies"), [("Data/Plugin.esp", new FolderFile(_tree.Path("ModA/other")))]);

        Numbers(Path.Combine(other.Folder, "Data"), Path.Combine(other.Folder, "Data/Plugin.esp")).Intersect(there).ShouldBeEmpty();

        static string[] Numbers(params string[] paths)
        {
            using var stat = Process.Start(new ProcessStartInfo("stat", ["-c", "%i", .. paths]) { RedirectStandardOutput = true })!;
            return stat.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }
    }

    /// <summary>Windows programs take a file of one volume serial and index for one file, whichever mount it is on.</summary>
    [Fact]
    public void NoFileOrFolderIsTheSameAsOneInAnotherMountMadeAtOnce()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows() && Mounting.Works, Mounting.Missing);
        _tree.File("ModA/other", "");
        using var other = MountedFolder.Mount(Helper, _tree.Dir("other mount"), _tree.Dir("other copies"), [("Data/Plugin.esp", new FolderFile(_tree.Path("ModA/other")))]);

        var there = Identities(Mounted.Folder, Data, Path.Combine(Data, "Plugin.esp"));
        Identities(other.Folder, Path.Combine(other.Folder, "Data"), Path.Combine(other.Folder, "Data/Plugin.esp")).Intersect(there).ShouldBeEmpty();

        static string[] Identities(params string[] paths)
        {
            const string Native = "Add-Type -Namespace W -Name F -MemberDefinition '"
                + "[DllImport(\"kernel32.dll\", CharSet = CharSet.Unicode, SetLastError = true)] public static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string n, uint a, uint s, IntPtr x, uint c, uint f, IntPtr t); "
                + "[DllImport(\"kernel32.dll\", SetLastError = true)] public static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint[] i);'; ";
            var each = string.Join("; ", paths.Select(p => $"$h = [W.F]::CreateFileW('{p}', 0, 7, [IntPtr]::Zero, 3, 0x02000000, [IntPtr]::Zero); $i = New-Object UInt32[] 13; "
                + "[void][W.F]::GetFileInformationByHandle($h, $i); $h.Dispose(); \"$($i[7]):$($i[11]):$($i[12])\""));
            using var shell = Process.Start(new ProcessStartInfo("powershell", ["-NoProfile", "-Command", Native + each]) { RedirectStandardOutput = true })!;
            var said = shell.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            said.Length.ShouldBe(paths.Length);
            return said;
        }
    }

    [Fact]
    public void FilesAreListedReadAndFoundUnderAnySpelling()
    {
        Directory.EnumerateFiles(Data, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Data, f).Replace('\\', '/'))
            .ShouldBe(["Plugin.esp", "Textures/Armor/a.dds", "Textures/b.dds"], ignoreOrder: true);
        string[] spellings = ["Textures/Armor/a.dds", "textures/armor/A.DDS", "TEXTURES\\Armor/a.dds", "textures\\armor\\a.dds"];
        foreach (var spelling in spellings)
        {
            File.ReadAllText(Path.Combine(Data, spelling)).ShouldBe("ModA/a.dds");
        }
        // as Windows code joins paths
        File.ReadAllText(Data + "\\Textures\\b.dds").ShouldBe("ModB/b.dds");
        File.Exists(Path.Combine(Data, "none")).ShouldBeFalse();
        new FileInfo(Path.Combine(Data, "Plugin.esp")).LastWriteTimeUtc.ShouldBe(File.GetLastWriteTimeUtc(_tree.Path("ModA/plugin")));
        Nothing();
    }

    [Fact]
    public void ManyThreadsReadingOneFolderUnderManySpellingsAllFindIt()
    {
        string[] spellings = ["Textures/Armor", "textures/armor", "TEXTURES/ARMOR", "textures\\Armor"];
        var data = Data;
        Parallel.For(0, 4000, new ParallelOptions { MaxDegreeOfParallelism = 16 }, i =>
            File.ReadAllText(Path.Combine(data, spellings[i % spellings.Length], i % 3 == 0 ? "A.dds" : "a.dds")).ShouldBe("ModA/a.dds"));
    }

    [Fact]
    public void WritingOverAFileLeavesTheModsOwn()
    {
        File.WriteAllText(Path.Combine(Data, "plugin.esp"), "new");
        File.AppendAllText(Path.Combine(Data, "PLUGIN.ESP"), " and more");
        using (var stream = new FileStream(Path.Combine(Data, "textures/b.dds"), FileMode.Open, FileAccess.ReadWrite))
        {
            stream.Seek(-3, SeekOrigin.End);
            stream.Write("XXX"u8);
        }

        File.ReadAllText(Path.Combine(Data, "Plugin.esp")).ShouldBe("new and more");
        File.ReadAllText(_tree.Path("ModA/plugin")).ShouldBe("ModA/plugin");
        File.ReadAllText(_tree.Path("ModB/b.dds")).ShouldBe("ModB/b.dds");
        Written().ShouldBe([("Plugin.esp", "new and more"), ("Textures/b.dds", "ModB/b.XXX")], ignoreOrder: true);
        Mounted.Changes().Deleted.ShouldBeEmpty();
    }

    [Fact]
    public void AFileWrittenCanBeReadOnDiskWhileAProgramStillReadsItInTheFolder()
    {
        File.WriteAllText(Path.Combine(Data, "Plugin.esp"), "new");

        using var reading = File.OpenRead(Path.Combine(Data, "Plugin.esp"));
        reading.ReadByte().ShouldBe('n');

        Written().ShouldBe([("Plugin.esp", "new")]);
    }

    [Fact]
    public void AFileChangedThroughMemoryIsWritten()
    {
        using (var map = MemoryMappedFile.CreateFromFile(Path.Combine(Data, "Plugin.esp"), FileMode.Open))
        using (var view = map.CreateViewAccessor())
        {
            view.ReadByte(0).ShouldBe((byte)'M');
            view.Write(0, (byte)'X');
        }

        Written().ShouldBe([("Plugin.esp", "XodA/plugin")]);
        File.ReadAllText(_tree.Path("ModA/plugin")).ShouldBe("ModA/plugin");
    }

    [Fact]
    public void ANewFileInNewFoldersIsFoundUnderEverySpellingAtOnce()
    {
        var data = Data;
        // asked for first, so each has been answered as missing
        File.Exists(Path.Combine(data, "skse/plugins/x.ini")).ShouldBeFalse();
        File.Exists(Path.Combine(data, "SKSE/Plugins/X.INI")).ShouldBeFalse();

        Directory.CreateDirectory(Path.Combine(data, "SKSE", "Plugins"));
        File.WriteAllText(Path.Combine(data, "SKSE\\Plugins\\x.ini"), "hello");

        File.ReadAllText(Path.Combine(data, "skse/plugins/x.ini")).ShouldBe("hello");
        File.ReadAllText(Path.Combine(data, "SKSE/Plugins/X.INI")).ShouldBe("hello");
        Directory.GetFiles(Path.Combine(data, "Skse/Plugins")).Select(Path.GetFileName).ShouldBe(["x.ini"]);
        Written().ShouldBe([("SKSE/Plugins/x.ini", "hello")]);
    }

    [Fact]
    public void ADeletedFileIsGoneUnderEverySpellingAtOnceAndStaysInItsMod()
    {
        var data = Data;
        File.Exists(Path.Combine(data, "Plugin.esp")).ShouldBeTrue();
        File.Exists(Path.Combine(data, "PLUGIN.ESP")).ShouldBeTrue();

        File.Delete(Path.Combine(data, "plugin.esp"));

        File.Exists(Path.Combine(data, "Plugin.esp")).ShouldBeFalse();
        File.Exists(Path.Combine(data, "PLUGIN.ESP")).ShouldBeFalse();
        File.Exists(_tree.Path("ModA/plugin")).ShouldBeTrue();
        Mounted.Changes().Deleted.ShouldBe(["Data/Plugin.esp"]);
    }

    [Fact]
    public void AFileMadeMovedAndDeletedUnderTheSpellingsItWasLookedForUnderIsFoundAsItIs()
    {
        var data = Data;
        File.Exists(Path.Combine(data, "new.esp")).ShouldBeFalse();
        File.Exists(Path.Combine(data, "moved.esp")).ShouldBeFalse();
        Directory.Exists(Path.Combine(data, "made")).ShouldBeFalse();

        File.WriteAllText(Path.Combine(data, "new.esp"), "made");
        Directory.CreateDirectory(Path.Combine(data, "made"));

        File.ReadAllText(Path.Combine(data, "new.esp")).ShouldBe("made");
        Directory.Exists(Path.Combine(data, "made")).ShouldBeTrue();

        File.Move(Path.Combine(data, "new.esp"), Path.Combine(data, "moved.esp"));

        File.Exists(Path.Combine(data, "new.esp")).ShouldBeFalse();
        File.ReadAllText(Path.Combine(data, "moved.esp")).ShouldBe("made");

        File.Delete(Path.Combine(data, "moved.esp"));
        Directory.Delete(Path.Combine(data, "made"));

        File.Exists(Path.Combine(data, "moved.esp")).ShouldBeFalse();
        Directory.Exists(Path.Combine(data, "made")).ShouldBeFalse();
    }

    [Fact]
    public void AFileMadeInAFolderLookedInUnderAnotherSpellingIsFoundThere()
    {
        var data = Data;
        File.Exists(Path.Combine(data, "textures/new.dds")).ShouldBeFalse();

        File.WriteAllText(Path.Combine(data, "Textures/new.dds"), "made");

        File.ReadAllText(Path.Combine(data, "textures/new.dds")).ShouldBe("made");
    }

    [Fact]
    public void AFileListedAndThenDeletedUnderAnotherSpellingIsGoneUnderTheListedOne()
    {
        var data = Data;
        Directory.GetFiles(data).Select(Path.GetFileName).ShouldContain("Plugin.esp");

        File.Delete(Path.Combine(data, "plugin.esp"));

        File.Exists(Path.Combine(data, "Plugin.esp")).ShouldBeFalse();
    }

    [Fact]
    public void AFileMovedIsFoundUnderEveryNewSpellingAndGoneUnderEveryOldOne()
    {
        var data = Data;
        File.Exists(Path.Combine(data, "PLUGIN.ESP")).ShouldBeTrue();
        File.Exists(Path.Combine(data, "MOVED.ESP")).ShouldBeFalse();

        File.Move(Path.Combine(data, "Plugin.esp"), Path.Combine(data, "moved.esp"));

        File.Exists(Path.Combine(data, "PLUGIN.ESP")).ShouldBeFalse();
        File.ReadAllText(Path.Combine(data, "MOVED.ESP")).ShouldBe("ModA/plugin");
    }

    [Fact]
    public void AFolderIsDeletedWithAllItHolds()
    {
        for (var i = 0; i < 500; i++)
        {
            File.WriteAllText(Path.Combine(Data, $"textures/{i}.dds"), "");
        }

        Directory.Delete(Path.Combine(Data, "textures"), recursive: true);

        Directory.Exists(Path.Combine(Data, "Textures")).ShouldBeFalse();
        Mounted.Changes().Deleted.ShouldBe(["Data/Textures/Armor/a.dds", "Data/Textures/b.dds"]);
        Mounted.Changes().Written.ShouldBeEmpty();
    }

    [Fact]
    public void FilesAndFoldersAreMovedAndCopied()
    {
        var data = Data;
        Should.Throw<IOException>(() => File.Move(Path.Combine(data, "Plugin.esp"), Path.Combine(data, "Textures/b.dds")));
        File.Move(Path.Combine(data, "Plugin.esp"), Path.Combine(data, "Moved.esp"));
        File.Move(Path.Combine(data, "Moved.esp"), Path.Combine(data, "textures/B.dds"), overwrite: true);
        File.Copy(Path.Combine(data, "textures/b.dds"), Path.Combine(data, "copy.dds"));
        Directory.Move(Path.Combine(data, "textures/armor"), Path.Combine(data, "Armor"));

        File.ReadAllText(Path.Combine(data, "Textures/b.dds")).ShouldBe("ModA/plugin");
        File.ReadAllText(Path.Combine(data, "armor/a.dds")).ShouldBe("ModA/a.dds");
        Written().ShouldBe([("Textures/B.dds", "ModA/plugin"), ("copy.dds", "ModA/plugin"), ("Armor/a.dds", "ModA/a.dds")], ignoreOrder: true);
        Mounted.Changes().Deleted.ShouldBe(["Data/Plugin.esp", "Data/Textures/Armor/a.dds"]);
    }

    [Fact]
    public void ABigFileComesBackAsItWasWritten()
    {
        var bytes = new byte[(5 << 20) + 123];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);

        File.WriteAllBytes(Path.Combine(Data, "big.bsa"), bytes);

        File.ReadAllBytes(Path.Combine(Data, "BIG.bsa")).ShouldBe(bytes);
        File.ReadAllBytes(Mounted.Changes().Written["Data/big.bsa"].Real).ShouldBe(bytes);
    }

    [Fact]
    public void ManyThreadsWritingManyFilesLoseNone()
    {
        var data = Data;
        Parallel.For(0, 500, i =>
        {
            File.WriteAllText(Path.Combine(data, $"textures/{i}.tmp"), $"{i}");
            File.Move(Path.Combine(data, $"Textures/{i}.tmp"), Path.Combine(data, $"TEXTURES/{i}.txt"));
            File.ReadAllText(Path.Combine(data, $"textures/{i}.TXT")).ShouldBe($"{i}");
        });

        Written().ShouldBe(Enumerable.Range(0, 500).Select(i => ($"Textures/{i}.txt", $"{i}")), ignoreOrder: true);
    }

    [Fact]
    public void AnotherProgramSeesTheFolderAndWhatItWritesIsKept()
    {
        using var shell = Process.Start(new ProcessStartInfo(
            OperatingSystem.IsWindows() ? "cmd" : "sh",
            OperatingSystem.IsWindows() ? ["/c", @"type plugin.esp > seen.txt && move seen.txt textures\moved.txt && del Plugin.esp"]
                : ["-c", "cat plugin.esp > seen.txt && mv seen.txt textures/moved.txt && rm Plugin.esp"])
        { WorkingDirectory = Data })!;
        shell.WaitForExit();

        shell.ExitCode.ShouldBe(0);
        Written().ShouldBe([("Textures/moved.txt", "ModA/plugin")]);
        Mounted.Changes().Deleted.ShouldBe(["Data/Plugin.esp"]);
    }

    [Fact]
    public void TheFolderHasTheFreeSpaceOfTheDiskItsCopiesAreOn() =>
        (new DriveInfo(Data).TotalSize >> 20).ShouldBe(new DriveInfo(_tree.Root).TotalSize >> 20);

    [Fact]
    public void AFolderClosedIsUnmountedEvenWithAFileInItOpenAndItsChangesStayReadable()
    {
        File.WriteAllText(Path.Combine(Data, "new.txt"), "kept");
        var changes = Mounted.Changes();
        using var open = File.OpenRead(Path.Combine(Data, "Plugin.esp"));

        Mounted.Dispose();

        Directory.EnumerateFileSystemEntries(Mounted.Folder).ShouldBeEmpty();
        File.ReadAllText(changes.Written["Data/new.txt"].Real).ShouldBe("kept");
    }

    [Fact]
    public async Task ARequestThatTookLongIsToldOfByTheHelperWithWhatItWasFor()
    {
        Assert.SkipUnless(Mounting.Works && OperatingSystem.IsLinux(), "a request is held up by a named pipe, made on Linux");
        var pipe = _tree.Path("pipe.esp");
        using (var making = Process.Start("mkfifo", pipe))
        {
            await making.WaitForExitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
        var told = new ConcurrentQueue<string>();
        using var mounted = MountedFolder.Mount(Helper, _tree.Dir("held"), _tree.Dir("held-copies"), [("Data/Held.esp", new FolderFile(pipe))], told.Enqueue);

        // the helper's opening of the pipe waits for a writer
        var reading = Task.Factory.StartNew(
            () => File.ReadAllBytes(Path.Combine(mounted.Folder, "Data", "Held.esp")), TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        await Task.Delay(300, TestContext.Current.CancellationToken).ConfigureAwait(true);
        // opened only: the file shows as empty, so its reader can close before a byte written arrives
        File.OpenHandle(pipe, FileMode.Open, FileAccess.Write).Dispose();
        await reading.ConfigureAwait(true);

        SpinWait.SpinUntil(() => told.Any(l => l.StartsWith("slow >", StringComparison.Ordinal) && l.Contains(": Open /Data/Held.esp took ", StringComparison.Ordinal)), TimeSpan.FromSeconds(10))
            .ShouldBeTrue(string.Join('\n', told));
    }

    [Fact]
    public void AFileShowsTheTimeGivenForItAndItsChangesCarryTheTimesSetInTheFolder()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        var (given, set) = (new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1234567), new DateTime(2021, 2, 3, 4, 5, 6, DateTimeKind.Utc).AddTicks(7654321));
        using var mounted = MountedFolder.Mount(
            Helper, _tree.Dir("timed"), _tree.Dir("timed-copies"), [("kept.nif", new FolderFile(_tree.File("a", "a"), given)), ("moved.nif", new FolderFile(_tree.File("b", "b"), given))]);
        string At(string path) => Path.Combine(mounted.Folder, path);

        new FileInfo(At("kept.nif")).LastWriteTimeUtc.ShouldBe(given);
        File.Move(At("moved.nif"), At("away.nif"));
        File.WriteAllText(At("made.nif"), "made");
        File.SetLastWriteTimeUtc(At("made.nif"), set);

        var written = mounted.Changes().Written;
        written.Keys.ShouldBe(["away.nif", "made.nif"], ignoreOrder: true);
        (written["away.nif"].Written, written["made.nif"].Written).ShouldBe((given, set));
    }

    [Fact]
    public void AFileThatIsALinkHasTheSizeTimeAndWholeContentOfTheFileItPointsAt()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        var (text, time) = (new string('x', 5000), new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        var (real, link) = (_tree.File("real", text), _tree.Path("link"));
        File.SetLastWriteTimeUtc(real, time);
        File.CreateSymbolicLink(link, real);
        using var mounted = MountedFolder.Mount(Helper, _tree.Dir("linked"), _tree.Dir("linked-copies"), [("a.nif", new FolderFile(link))]);
        var shown = new FileInfo(Path.Combine(mounted.Folder, "a.nif"));

        (shown.Length, shown.LastWriteTimeUtc).ShouldBe((5000, time));
        File.ReadAllText(shown.FullName).ShouldBe(text);
        File.AppendAllText(shown.FullName, "more");

        File.ReadAllText(mounted.Changes().Written["a.nif"].Real).ShouldBe(text + "more");
        File.ReadAllText(real).ShouldBe(text);
    }

    [Fact]
    public void AHelperKilledLeavesNothingMountedAndIsToldApart()
    {
        using (var helper = Process.GetProcessById(Mounted.HelperId))
        {
            helper.Kill();
            helper.WaitForExit();
        }

        Should.Throw<MountException>(Mounted.Changes).Stopped.ShouldBeTrue();
        if (OperatingSystem.IsLinux())
        {
            SpinWait.SpinUntil(() => !File.ReadAllText("/proc/self/mountinfo").Contains(Mounted.Folder, StringComparison.Ordinal), TimeSpan.FromSeconds(10)).ShouldBeTrue();
        }
        Directory.EnumerateFileSystemEntries(Mounted.Folder).ShouldBeEmpty();
    }

    [Fact]
    public void AFolderThatCannotBeMountedSaysWhy()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        var failed = Should.Throw<MountException>(() => MountedFolder.Mount(Helper, _tree.Path("none"), _tree.Dir("copies"), []));

        failed.Message.ShouldContain("none");
        (failed.NotInstalled, failed.Stopped).ShouldBe((false, false));
    }

    [Fact]
    public void WithoutWhatMountsFoldersItSaysThatIsNotInstalled()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "only Linux mounts with fusermount3");
        var bare = _tree.File("bare.sh", $"#!/bin/sh\nPATH=/none exec '{Helper}'\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(bare, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }

        var failed = Should.Throw<MountException>(() => MountedFolder.Mount(bare, _tree.Dir("mount"), _tree.Dir("copies"), []));

        failed.NotInstalled.ShouldBeTrue();
        failed.Message.ShouldContain("fusermount3");
    }

    [Fact]
    public void AHelperThatIsNotThereSaysSo() =>
        Should.Throw<MountException>(() => MountedFolder.Mount(_tree.Path("no-helper"), _tree.Dir("mount"), _tree.Dir("copies"), [])).Message.ShouldContain("no-helper");

    // each file on disk holds its own path there
    private MountedFolder Mount(params (string Path, string Real)[] files) =>
        MountedFolder.Mount(Helper, _tree.Dir("mounted"), _tree.Dir("written"), [.. files.Select(f => (f.Path, new FolderFile(_tree.File(f.Real, f.Real))))]);

    private List<(string Path, string Text)> Written() => [.. Mounted.Changes().Written.Select(w => (w.Key["Data/".Length..], File.ReadAllText(w.Value.Real)))];

    private void Nothing()
    {
        Mounted.Changes().Written.ShouldBeEmpty();
        Mounted.Changes().Deleted.ShouldBeEmpty();
    }
}
