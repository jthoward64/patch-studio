// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Tests.Support;

/// <summary>A small Fallout 4 world: two cells far apart, each with ground and a box that has a model for far away, whose textures are in an archive.</summary>
public static class DistantWorld
{
    /// <summary>The world's editor ID.</summary>
    public const string Name = "TestWorld";

    /// <summary>The files of the boxes, near the world's middle and far from it.</summary>
    public const string Near = "meshes/terrain/testworld/objects/testworld.4.0.0.bto", Far = "meshes/terrain/testworld/objects/testworld.4.8.0.bto";

    private const byte Bgra = 87;
    private const int HasDistantLod = 0x8000;

    /// <summary>Its loose files, by data path.</summary>
    public static IReadOnlyDictionary<string, byte[]> Files { get; } = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["LODSettings/TestWorld.lod"] = Tree(),
        ["Meshes/LOD/Box.nif"] = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", "fallout4", "lod", "box.nif")),
        ["Textures/Terrain/TestWorld/TestWorld.4.0.0.dds"] = [1],
        ["Textures/Terrain/TestWorld/TestWorld.4.0.0_n.dds"] = [1],
        ["Textures/Terrain/TestWorld/TestWorld.8.0.0.dds"] = [1],
        ["Textures/Terrain/TestWorld/TestWorld.8.0.0_n.dds"] = [1],
    };

    /// <summary>A game folder with only this world, in <c>game</c>; one more run writes the plugin again.</summary>
    /// <param name="tree">Where.</param>
    /// <param name="farBox">Where the far box is in its cell.</param>
    public static GameDataFolder Game(TempTree tree, float farBox = 1000)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var (path, bytes) in Files.Where(f => !File.Exists(tree.Path("game/Data/" + f.Key))))
        {
            tree.File("game/Data/" + path, bytes);
        }
        Plugin(tree.Path("game/Data/World.esm"), farBox);
        Textures(tree.Path("game/Data/World - Textures.ba2"), 0x80);
        return new(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*World.esm\n"));
    }

    /// <summary>Writes the plugin.</summary>
    public static void Plugin(string path, float farBox)
    {
        var mod = new Fallout4Mod(ModKey.FromFileName(Path.GetFileName(path)), Fallout4Release.Fallout4);
        var box = mod.Statics.AddNew("Box");
        box.MajorRecordFlagsRaw |= HasDistantLod;
        box.ObjectBounds = new() { First = new(-300, -300, 0), Second = new(300, 300, 600) };
        box.Model = new Model { File = "Box.nif" };
        box.DistantLods.SetTo(Enumerable.Range(0, 4).Select(_ => new DistantLod { Mesh = @"LOD\Box.nif" }));
        var world = mod.Worldspaces.AddNew(Name);
        world.SubCells.Add(new WorldspaceBlock
        {
            GroupType = GroupTypeEnum.ExteriorCellBlock,
            Items = [new WorldspaceSubBlock { GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [Ground(mod, box, 0, 1000), Ground(mod, box, 8, (8 * 4096) + farBox)] }],
        });
        mod.WriteToBinary(path);
    }

    /// <summary>Writes an archive with the box's textures, all of one shade.</summary>
    public static void Textures(string archive, byte shade) => TestBa2.WriteTextures(
        archive, [.. ((string[])["d", "n", "s"]).Select(k => ($@"Textures\LOD\Rock_{k}.dds", 64, 64, Bgra, (byte)1, Enumerable.Repeat(shade, 64 * 64 * 4).ToArray()))]);

    /// <summary>A texture of one shade.</summary>
    public static byte[] Dds(byte shade)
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

    // from cell 0, 0, 16 cells to a side, levels 4 to 8
    private static byte[] Tree()
    {
        var bytes = new byte[16];
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), 16);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), 4);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(12), 8);
        return bytes;
    }

    private static Cell Ground(Fallout4Mod mod, Static box, int x, float boxAt) => new(mod)
    {
        Grid = new CellGrid { Point = new P2Int(x, 0) },
        Landscape = new Landscape(mod) { VertexHeightMap = new LandscapeVertexHeightMap { Offset = 10, HeightMap = new Array2d<sbyte>(new P2Int(33, 33), 0) } },
        Temporary = [new PlacedObject(mod) { Base = box.ToNullableLink<IPlaceableObjectGetter>(), Position = new P3Float(boxAt, 1000, 80) }],
    };
}
