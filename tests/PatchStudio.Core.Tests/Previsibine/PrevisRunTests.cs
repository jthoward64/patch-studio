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
    public void NothingToBuildWritesAndLogsOnlyThePluginsIndex()
    {
        var log = new ToolLog();

        PrevisRun.Run("My Patch.esp", [], _ => null, Output, log, TestContext.Current.CancellationToken).ShouldBeEmpty();

        Made().ShouldBe(["My Patch.cdx"]);
        log.Lines.ShouldBe(["My Patch.cdx"]);
    }

    [Fact]
    public void AClusterWithoutItsCentreCellFailsBeforeAnythingIsBuilt()
    {
        var reads = 0;
        var e = Should.Throw<InvalidOperationException>(() => PrevisRun.Run("Patch.esp", [Cell(Centre + 1, -17, 15, refs: [])], _ =>
        {
            Interlocked.Increment(ref reads);
            return null;
        }, Output));

        e.Message.ShouldContain("centre cell");
        reads.ShouldBe(0);
    }

    [Fact]
    public void AReadThatThrowsFailsTheRunWithItsOwnException()
    {
        var cells = Cluster(precombine: true);

        var e = Should.Throw<IOException>(() => PrevisRun.Run("Patch.esp", cells, _ => throw new IOException("disk gone"), Output));

        e.Message.ShouldBe("disk gone");
    }

    [Fact]
    public void AFileThatCannotBeWrittenFailsTheRunWithItsOwnException()
    {
        _tree.File("taken", "");

        Should.Throw<IOException>(() => PrevisRun.Run("Patch.esp", [], _ => null, _tree.Path("taken")));
    }

    [Fact]
    public void ACancelledRunStopsAtTheNextFileItFinishes()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        Should.Throw<OperationCanceledException>(() => PrevisRun.Run("Patch.esp", [], _ => null, Output, cancel: cancel.Token));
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
        Directory.CreateDirectory(Output);
        var path = Path.Combine(Output, "file");
        File.WriteAllBytes(path, bytes);

        using var lent = new LentFile(path);

        lent.Bytes.SequenceEqual(bytes).ShouldBeTrue();
    }

    [Fact]
    public void AClustersTomeCullsItsListedReferenceAndEveryCellNamesTheCentre()
    {
        var asked = new ConcurrentBag<string>();
        IReadOnlyList<PrevisCellRecords> cells;
        try
        {
            cells = PrevisRun.Run("Patch.esp", Cluster(precombine: false), path =>
            {
                asked.Add(path);
                return null;
            }, Output, cancel: TestContext.Current.CancellationToken);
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

    private string Output => _tree.Path("made");

    private IEnumerable<string> Made() =>
        Directory.Exists(Output) ? Directory.EnumerateFiles(Output, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Output, f).Replace('\\', '/')) : [];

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
        id, "Fallout4.esm", new PrevisExterior(0x3C, "Fallout4.esm", x, y, new PrevisLand(id + 0x100000, 0, new sbyte[33 * 33]), 0), [], refs,
        [.. refs.Select(r => r.FormId)], [], Precombine: false, Previs: true);
}
