// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.DynDolod;
using PatchStudio.Lod.Helper;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

/// <summary>Runs EasyLODF4's code over a small world: two cells far apart, each with ground and a box, whose textures are in an archive.</summary>
public sealed class LodHelperTests : IDisposable
{
    private const string Near = "meshes/terrain/testworld/objects/testworld.4.0.0.bto", Far = "meshes/terrain/testworld/objects/testworld.4.8.0.bto";
    private const byte Bgra = 87;
    private const int HasDistantLod = 0x8000;

    private readonly TempTree _tree = new();
    private readonly Dictionary<string, GivenFile> _files = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly List<string> _archives = [];
    private readonly List<string> _worlds = [];
    private readonly ToolLog _log = new();

    public LodHelperTests()
    {
        Plugin(farBox: 1000);
        Loose("LODSettings/TestWorld.lod", Tree());
        Loose("Meshes/LOD/Box.nif", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", "fallout4", "lod", "box.nif")));
        foreach (var level in (int[])[4, 8])
        {
            Loose($"Textures/Terrain/TestWorld/TestWorld.{level}.0.0.dds", [1]);
            Loose($"Textures/Terrain/TestWorld/TestWorld.{level}.0.0_n.dds", [1]);
        }
        Textures("Boxes - Textures.ba2", 0x80);
    }

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void ItMakesTheLodAndTellsWhatItLookedAtAndLeftOut()
    {
        var reply = Run();

        (reply.TerrainTiles, reply.ObjectTiles, reply.Kept, reply.Removed).ShouldBe((2, 4, 0, 0));
        reply.Skipped.ShouldBe([new("TestWorld", 2, 4)]);
        Made().Count.ShouldBe(reply.Written);
        Made().IsSupersetOf([Near, Far, "meshes/terrain/testworld/testworld.8.0.0.btr"]).ShouldBeTrue();
        _worlds.ShouldBe(["TestWorld"]);
        _log.Lines.ShouldContain(l => l.StartsWith("TestWorld: objects: 2 placed statics, 4 tiles", StringComparison.Ordinal));
        reply.Files.ShouldContain("lodsettings/testworld.lod");
        reply.Files.ShouldContain("meshes/lod/box.nif");
        reply.Files.ShouldContain("textures/lod/rock_d.dds");
        reply.Files.ShouldContain("textures/terrain/testworld/testworld.4.8.0.dds", "a texture that is missing changes what is made once it is there");
    }

    [Fact]
    public void WhatDidNotChangeIsKeptAndWhatNothingAsksForAnyMoreGoes()
    {
        var first = Run();
        var before = Bytes();

        var again = Run();
        (again.Written, again.Kept, again.Removed).ShouldBe((0, first.Written, 0));

        Plugin(farBox: 2000);
        var moved = Run();
        (moved.Written, moved.Removed).ShouldBe((2, 0));
        Bytes()[Near].ShouldBe(before[Near]);
        Bytes()[Far].ShouldNotBe(before[Far]);

        var bare = Run(new Fallout4LodSettings(Terrain: false, TextureSize: 0));
        bare.TerrainTiles.ShouldBe(0);
        Made().ShouldAllBe(f => f.EndsWith(".bto"));
        Made().Count.ShouldBe(4);
    }

    [Fact]
    public void AFileCountsAsTheSameWhereverItIsByWhenItWasWritten()
    {
        const string texture = "textures/lod/rock_d.dds";
        var written = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        _files[texture] = new(_tree.File("one/texture", Dds(0x10)), written);
        Run();

        _files[texture] = new(_tree.File("two/texture", Dds(0x10)), written);
        Run().Written.ShouldBe(0);

        _files[texture] = new(_tree.File("three/texture", Dds(0x20)), written.AddSeconds(1));
        Run().Written.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void ALooseFileWinsOverAnArchiveAndALaterArchiveOverAnEarlier()
    {
        Run();
        var gray = Sheet();

        Textures("Later - Textures.ba2", 0xF0);
        Run();
        var light = Sheet();
        light.ShouldNotBe(gray);

        Loose("textures/lod/rock_d.dds", Dds(0x10));
        Run();
        Sheet().ShouldNotBe(light);
        Sheet().ShouldNotBe(gray);
    }

    [Fact]
    public void OnlyTheWorldsAskedForAreMade()
    {
        Should.Throw<LodFailedException>(() => Run(worlds: ["Elsewhere"])).Failure.ShouldBe(LodFailure.Stopped);
        _worlds.ShouldBeEmpty();

        Run(worlds: ["TESTWORLD"]).ObjectTiles.ShouldBe(4);
        _worlds.ShouldBe(["TestWorld"]);
    }

    [Fact]
    public void AFileThatIsGoneStopsItAndSaysWhich()
    {
        File.Delete(_files["Meshes/LOD/Box.nif"].Real);

        Should.Throw<LodFailedException>(() => Run()).Message.ShouldContain("Box.nif");
    }

    [Fact]
    public void ASaveThatCannotBeReadIsToldAndTheRestIsMade()
    {
        Run(save: _tree.File("broken.fos", "no save")).ObjectTiles.ShouldBe(4);

        _log.Lines.ShouldContain(l => l.Contains("broken.fos could not be read", StringComparison.Ordinal));
    }

    private LodReply Run(Fallout4LodSettings? settings = null, IReadOnlyList<string>? worlds = null, string? save = null)
    {
        _worlds.Clear();
        var (output, run) = (_tree.Dir("out"), _tree.Dir($"runs/{Guid.NewGuid():N}"));
        return LodHelper.Run(
            new([new("Test.esm", _tree.Path("Test.esm"))], _files, _archives, output, _tree.Dir("cache"), save, worlds ?? [], settings ?? new()),
            run, _worlds.Add, _log, TestContext.Current.CancellationToken);
    }

    private void Loose(string path, byte[] bytes) => _files[path] = new(_tree.File("loose/" + path, bytes));

    private void Textures(string archive, byte shade)
    {
        TestBa2.WriteTextures(_tree.Path(archive), [.. ((string[])["d", "n", "s"]).Select(k => ($@"Textures\LOD\Rock_{k}.dds", 64, 64, Bgra, (byte)1, Enumerable.Repeat(shade, 64 * 64 * 4).ToArray()))]);
        _archives.Add(_tree.Path(archive));
    }

    private Dictionary<string, byte[]> Bytes() => Directory.EnumerateFiles(_tree.Path("out"), "*", SearchOption.AllDirectories)
        .ToDictionary(f => Path.GetRelativePath(_tree.Path("out"), f).Replace('\\', '/'), File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);

    private HashSet<string> Made() => Bytes().Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);

    private byte[] Sheet() => Bytes()["textures/terrain/testworld/objects/easylodf4_objects0.dds"];

    // from cell 0, 0, 16 cells to a side, levels 4 to 8
    private static byte[] Tree()
    {
        var bytes = new byte[16];
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), 16);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), 4);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(12), 8);
        return bytes;
    }

    private static byte[] Dds(byte shade)
    {
        var bytes = new byte[128 + (64 * 64 * 4)];
        "DDS "u8.CopyTo(bytes);
        foreach (var (at, value) in ((int, uint)[])[(4, 124), (8, 0x100F), (12, 64), (16, 64), (20, 256), (28, 1), (76, 32), (80, 0x41), (88, 32), (92, 0xFF0000), (96, 0xFF00), (100, 0xFF), (104, 0xFF000000), (108, 0x1000)])
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(at), value);
        }
        bytes.AsSpan(128).Fill(shade);
        return bytes;
    }

    private void Plugin(float farBox)
    {
        var mod = new Fallout4Mod(ModKey.FromFileName("Test.esm"), Fallout4Release.Fallout4);
        var box = mod.Statics.AddNew("Box");
        box.MajorRecordFlagsRaw |= HasDistantLod;
        box.ObjectBounds = new() { First = new(-300, -300, 0), Second = new(300, 300, 600) };
        box.Model = new Model { File = "Box.nif" };
        box.DistantLods.SetTo(Enumerable.Range(0, 4).Select(_ => new DistantLod { Mesh = @"LOD\Box.nif" }));
        var world = mod.Worldspaces.AddNew("TestWorld");
        world.SubCells.Add(new WorldspaceBlock
        {
            GroupType = GroupTypeEnum.ExteriorCellBlock,
            Items = [new WorldspaceSubBlock { GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [Ground(mod, box, 0, 1000), Ground(mod, box, 8, (8 * 4096) + farBox)] }],
        });
        mod.WriteToBinary(_tree.Path("Test.esm"));
    }

    private static Cell Ground(Fallout4Mod mod, Static box, int x, float boxAt) => new(mod)
    {
        Grid = new CellGrid { Point = new P2Int(x, 0) },
        Landscape = new Landscape(mod) { VertexHeightMap = new LandscapeVertexHeightMap { Offset = 10, HeightMap = new Array2d<sbyte>(new P2Int(33, 33), 0) } },
        Temporary = [new PlacedObject(mod) { Base = box.ToNullableLink<IPlaceableObjectGetter>(), Position = new P3Float(boxAt, 1000, 80) }],
    };
}
