// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Numerics;
using PatchStudio.Previsibine;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Previsibine;

/// <summary>previsibine's library through its C API.</summary>
public sealed class PrevisRunTests : IDisposable
{
    private const uint Centre = 0xDE24;
    private const uint Chair = 0x1234;
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void TheLibraryHasTheInterfaceTheStructsAreWrittenFor() => Native.InterfaceOf().ShouldBe(Native.Interface);

    [Fact]
    public void NothingToBuildWritesAndLogsOnlyThePluginsIndex()
    {
        var log = new ToolLog();

        Run("My Patch.esp", [], _ => null, log, TestContext.Current.CancellationToken).ShouldBeEmpty();

        Made().ShouldBe(["My Patch.cdx"]);
        log.Lines.ShouldBe(["My Patch.cdx"]);
    }

    [Fact]
    public void AClusterWithoutItsCentreCellFailsBeforeAnythingIsBuilt()
    {
        var reads = 0;
        var e = Should.Throw<InvalidOperationException>(() => Run("Patch.esp", [Cell(Centre + 1, -17, 15, refs: [])], _ =>
        {
            Interlocked.Increment(ref reads);
            return null;
        }));

        e.Message.ShouldContain("centre cell");
        reads.ShouldBe(0);
    }

    [Fact]
    public void AReadThatThrowsFailsTheRunWithItsOwnException()
    {
        var cells = Cluster(precombine: true);

        var e = Should.Throw<IOException>(() => Run("Patch.esp", cells, _ => throw new IOException("disk gone")));

        e.Message.ShouldBe("disk gone");
    }

    [Fact]
    public void AFileThatCannotBeWrittenFailsTheRunWithItsOwnException()
    {
        using var output = new PrevisOutput(Folder, PrevisBefore.None);
        Directory.Delete(Path.Combine(Folder, "files"));
        _tree.File("made/files", "");

        Should.Throw<IOException>(() => PrevisRun.Run("Patch.esp", [], _ => null, output));
    }

    [Fact]
    public void ACancelledRunStopsAtTheNextFileItFinishes()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        Should.Throw<OperationCanceledException>(() => Run("Patch.esp", [], _ => null, cancel: cancel.Token));
        Made().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData((1 << 20) - 1)]
    [InlineData(1 << 20)]
    [InlineData((3 << 20) + 7)]
    public void AFileIsLentWhole(int length)
    {
        byte[] bytes = [.. Enumerable.Range(0, length).Select(i => (byte)((i * 31) >> 5))];
        var path = _tree.File("file", "");
        File.WriteAllBytes(path, bytes);

        using var lent = new LentFile(File.OpenRead(path));

        lent.Bytes.SequenceEqual(bytes).ShouldBeTrue();
    }

    [Fact]
    public void AClustersTomeCullsItsListedReferenceAndEveryCellNamesTheCentre()
    {
        var asked = new ConcurrentBag<string>();
        IReadOnlyList<PrevisCellRecords> cells;
        try
        {
            cells = Run("Patch.esp", Cluster(precombine: false), path =>
            {
                asked.Add(path);
                return null;
            }, cancel: TestContext.Current.CancellationToken);
        }
        catch (InvalidOperationException e) when (e.Message.Contains("no GPU", StringComparison.Ordinal))
        {
            Assert.Skip(e.Message);
            return;
        }

        asked.ShouldContain(p => p.EndsWith("chair.nif", StringComparison.OrdinalIgnoreCase));
        Made().ShouldBe(["vis/fallout4.esm/0000de24.uvd", "Patch.cdx"], ignoreOrder: true);
        cells.Count.ShouldBe(9);
        cells.ShouldAllBe(c => c.InTomeOf == Centre && c.Combined == null);
        cells.Single(c => c.FormId == Centre).Physics.ShouldBe([Chair]);
        cells.Where(c => c.FormId != Centre).ShouldAllBe(c => c.Physics != null && c.Physics.Count == 0);
    }

    [Fact]
    public void ARunGoesOnFromOneThatDidNotEndAndGivesTheSameFiles()
    {
        var cells = Cluster(precombine: true);
        const string Tome = "vis\\fallout4.esm\\0000de24.uvd";
        try
        {
            Run("Patch.esp", cells, _ => null, cancel: TestContext.Current.CancellationToken);
        }
        catch (InvalidOperationException e) when (e.Message.Contains("no GPU", StringComparison.Ordinal))
        {
            Assert.Skip(e.Message);
            return;
        }
        var first = Files(Path.Combine(Folder, "files"));
        _tree.File("made/files/vis/other.esm/00000001.uvd", "of cells no longer asked for");
        var log = new ToolLog();

        using (var output = new PrevisOutput(Folder, PrevisBefore.None))
        {
            output.Notes.ShouldNotBeEmpty();
            Should.Throw<IOException>(() => new PrevisOutput(Folder, PrevisBefore.None));
            var made = PrevisRun.Run("Patch.esp", cells, _ => null, output, log, TestContext.Current.CancellationToken);
            made.Kept.ShouldContain(Tome, StringComparer.OrdinalIgnoreCase);
            output.Give(made.Kept, _tree.Path("given"));
        }

        log.Lines.ShouldContain($"Kept {Tome}", StringComparer.OrdinalIgnoreCase);
        var given = Files(_tree.Path("given"));
        given.Keys.ShouldBe(first.Keys, ignoreOrder: true);
        given.ShouldAllBe(f => f.Value.SequenceEqual(first[f.Key]));
        Directory.Exists(Folder).ShouldBeFalse();
    }

    private string Folder => _tree.Path("made");

    private IReadOnlyList<PrevisCellRecords> Run(string plugin, IReadOnlyList<PrevisCell> cells, Func<string, Stream?> open, ToolLog? log = null, CancellationToken cancel = default)
    {
        using var output = new PrevisOutput(Folder, PrevisBefore.None);
        return PrevisRun.Run(plugin, cells, open, output, log, cancel).Cells;
    }

    private Dictionary<string, byte[]>.KeyCollection Made() => Files(Path.Combine(Folder, "files")).Keys;

    private static Dictionary<string, byte[]> Files(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), File.ReadAllBytes);

    // the 3 x 3 cells around (-18, 15), flat, with a chair in the middle one
    private static List<PrevisCell> Cluster(bool precombine)
    {
        var chair = new PrevisRef(
            Chair, PrevisBaseKind.Furniture, "Furniture\\Chair.nif", [], null, null, new Vector3((-18 * 4096) + 2048, (15 * 4096) + 2048, 0),
            Vector3.Zero, 1, new PrevisBounds(new Vector3(-20, -20, 0), new Vector3(20, 20, 40)), 0, 0, PrevisFacts.None, [], 0);
        var cells = new List<PrevisCell>();
        for (var x = -19; x <= -17; x++)
        {
            for (var y = 14; y <= 16; y++)
            {
                var id = (uint)(Centre + ((x + 18) * 0x21) + (y - 15));
                cells.Add(Cell(id, x, y, id == Centre ? [chair] : []) with { Precombine = precombine });
            }
        }
        return cells;
    }

    private static PrevisCell Cell(uint id, int x, int y, IReadOnlyList<PrevisRef> refs) => new(
        id, "Fallout4.esm", new PrevisExterior(0x3C, "Fallout4.esm", x, y, new PrevisLand(id + 0x100000, 0, new sbyte[33 * 33]), 0, 768), [], refs,
        [.. refs.Select(r => r.FormId)], [], Precombine: false, Previs: true);
}
