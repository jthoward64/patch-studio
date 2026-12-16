// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.VirtualFiles;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.VirtualFiles;

public sealed class DataFileSystemTests
{
    [Fact]
    public void ListsTheMergedDataFolderWithoutArchives()
    {
        using var tree = new TempTree();
        var fs = Mount(tree);
        var data = fs.DataFolder;

        fs.Directory.Exists(data).ShouldBeTrue();
        fs.Directory.Exists(Path.Combine(data, "MESHES")).ShouldBeTrue();
        fs.Directory.Exists(Path.Combine(data, "nowhere")).ShouldBeFalse();
        fs.Directory.GetFiles(data).Select(Path.GetFileName).ShouldBe(["Plugin.esp"]);
        fs.Directory.GetFiles(Path.Combine(data, "strings"), "*.STRINGS").Select(Path.GetFileName).ShouldBe(["x.strings"]);
        fs.Directory.EnumerateFiles(data, "*.nif", SearchOption.AllDirectories).Select(Path.GetFileName).ShouldBe(["a.nif"]);
        fs.Directory.GetDirectories(data).Select(Path.GetFileName).ShouldBe(["meshes", "strings"], ignoreOrder: true);
    }

    [Fact]
    public void ReadsLooseAndArchivedFilesAndRefusesWrites()
    {
        using var tree = new TempTree();
        var fs = Mount(tree);
        var mesh = Path.Combine(fs.DataFolder, "meshes", "a.nif");

        fs.File.Exists(mesh).ShouldBeTrue();
        fs.File.ReadAllText(mesh).ShouldBe("loose");
        fs.File.ReadAllBytes(Path.Combine(fs.DataFolder, "strings", "x.strings")).ShouldBe("archived"u8.ToArray());
        fs.File.Exists(Path.Combine(fs.DataFolder, "Test.ba2")).ShouldBeFalse();
        Should.Throw<NotSupportedException>(() => fs.File.Open(mesh, FileMode.Open, FileAccess.ReadWrite));
        Should.Throw<FileNotFoundException>(() => fs.File.OpenRead(Path.Combine(fs.DataFolder, "missing.nif")));
    }

    [Fact]
    public void ReadsADataFolderFileWholeIntoOneArrayOfItsSize()
    {
        using var tree = new TempTree();
        var content = new byte[1 << 20];
        for (var i = 0; i < content.Length; i++)
        {
            content[i] = (byte)(i * 31);
        }
        tree.File("game/Data/strings/big.strings", content);
        var fs = Mount(tree);
        var path = Path.Combine(fs.DataFolder, "strings", "big.strings");
        fs.File.ReadAllBytes(path);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var read = fs.File.ReadAllBytes(path);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        read.ShouldBe(content);
        allocated.ShouldBeLessThan(content.Length + (64L << 10));
    }

    [Fact]
    public void RefusesEverythingElseInTheDataFolderWithoutTouchingTheDisk()
    {
        using var tree = new TempTree();
        var fs = Mount(tree);
        var data = fs.DataFolder;
        var mesh = Path.Combine(data, "meshes", "a.nif");
        var outside = tree.File("outside.txt", "x");

        Should.Throw<NotSupportedException>(() => fs.Directory.CreateDirectory(Path.Combine(data, "new")));
        Should.Throw<NotSupportedException>(() => fs.File.WriteAllText(Path.Combine(data, "new.txt"), "x"));
        Should.Throw<NotSupportedException>(() => fs.File.AppendAllLines(mesh, ["x"]));
        Should.Throw<NotSupportedException>(() => fs.File.Copy(outside, Path.Combine(data, "copy.txt")));
        Should.Throw<NotSupportedException>(() => fs.File.Move(mesh, tree.Path("moved.nif")));
        Should.Throw<NotSupportedException>(() => fs.File.Replace(outside, tree.Path("other.txt"), Path.Combine(data, "backup.txt")));
        Should.Throw<NotSupportedException>(() => fs.FileInfo.New(mesh));
        Should.Throw<NotSupportedException>(() => fs.DirectoryInfo.New(data));
        Directory.Exists(Path.GetDirectoryName(data)).ShouldBeFalse();
    }

    [Fact]
    public void OtherPathsAreReal()
    {
        using var tree = new TempTree();
        var fs = Mount(tree);
        var real = tree.File("elsewhere/note.txt", "real");

        fs.File.Exists(real).ShouldBeTrue();
        fs.File.ReadAllText(real).ShouldBe("real");
        fs.Directory.GetFiles(tree.Path("elsewhere")).ShouldBe([real]);
        fs.Directory.CreateDirectory(tree.Path("elsewhere/new"));
        fs.File.WriteAllText(tree.Path("elsewhere/new/written.txt"), "written");
        File.ReadAllText(tree.Path("elsewhere/new/written.txt")).ShouldBe("written");
        fs.FileInfo.New(real).Length.ShouldBe(4);
    }

    private static DataFileSystem Mount(TempTree tree)
    {
        tree.File("game/Data/meshes/a.nif", "loose");
        tree.File("game/Data/Plugin.esp", "not read here");
        TestBa2.Write(tree.Path("game/Data/Test.ba2"), [("meshes/a.nif", "archived"), ("strings/x.strings", "archived")]);
        tree.File("game/Fallout4_Default.ini", "[Archive]\nSResourceArchiveList=Test.ba2\n");
        return new DataFileSystem(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))));
    }
}
