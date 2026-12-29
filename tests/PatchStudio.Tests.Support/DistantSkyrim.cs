// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Tests.Support;

/// <summary>A small Skyrim world: two cells far apart, each with ground, a rock that has a model for far away and a tree, whose textures are in an archive.</summary>
public static class DistantSkyrim
{
    /// <summary>The world's editor ID.</summary>
    public const string Name = "TestWorld";

    /// <summary>The files of the rocks and trees, near the world's middle and far from it.</summary>
    public const string Near = "meshes/terrain/testworld/objects/testworld.4.0.0.bto", Far = "meshes/terrain/testworld/objects/testworld.4.8.0.bto";

    private const int HasDistantLod = 0x8000, VisibleWhenDistant = 0x8000;

    /// <summary>Its loose files, by data path.</summary>
    public static IReadOnlyDictionary<string, byte[]> Files { get; } = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["LODSettings/TestWorld.lod"] = Tree(),
        ["Meshes/LOD/Rock_lod.nif"] = Mesh("rock_lod.nif"),
        ["Meshes/Tree.nif"] = Mesh("tree.nif"),
    };

    /// <summary>A game folder with only this world, in <c>game</c>; one more run writes the plugin again.</summary>
    /// <param name="tree">Where.</param>
    /// <param name="farRock">Where the far rock is in its cell.</param>
    public static GameDataFolder Game(TempTree tree, float farRock = 1000)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var (path, bytes) in Files.Where(f => !File.Exists(tree.Path("game/Data/" + f.Key))))
        {
            tree.File("game/Data/" + path, bytes);
        }
        Plugin(tree.Path("game/Data/World.esm"), farRock);
        if (!File.Exists(tree.Path("game/Data/World.bsa")))
        {
            Textures(tree.Path("game/Data/World.bsa"));
        }
        return new(GameRelease.SkyrimSE, tree.Path("game"), tree.File("plugins.txt", "*World.esm\n"));
    }

    /// <summary>Writes the plugin.</summary>
    public static void Plugin(string path, float farRock)
    {
        var mod = new SkyrimMod(ModKey.FromFileName(Path.GetFileName(path)), SkyrimRelease.SkyrimSE);
        var textures = mod.TextureSets.AddNew("DirtTextures");
        (textures.Diffuse, textures.NormalOrGloss) = (@"landscape\dirt.dds", @"landscape\dirt_n.dds");
        var dirt = mod.LandscapeTextures.AddNew("Dirt");
        dirt.TextureSet.SetTo(textures);
        var rock = mod.Statics.AddNew("Rock");
        rock.MajorRecordFlagsRaw |= HasDistantLod;
        rock.ObjectBounds = new() { First = new(-300, -300, 0), Second = new(300, 300, 600) };
        rock.Model = new Model { File = "Rock.nif" };
        rock.Lod = new Lod { Level0 = @"LOD\Rock_lod.nif", Level1 = @"LOD\Rock_lod.nif", Level2 = @"LOD\Rock_lod.nif", Level3 = @"LOD\Rock_lod.nif" };
        var tree = mod.Trees.AddNew("Tree");
        tree.ObjectBounds = new() { First = new(-400, -400, 0), Second = new(400, 400, 1000) };
        tree.Model = new Model { File = "Tree.nif" };
        var world = mod.Worldspaces.AddNew(Name);
        world.SubCells.Add(new WorldspaceBlock
        {
            GroupType = GroupTypeEnum.ExteriorCellBlock,
            Items = [new WorldspaceSubBlock { GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [Ground(mod, (dirt, rock, tree), 0, 1000), Ground(mod, (dirt, rock, tree), 8, farRock)] }],
        });
        mod.WriteToBinary(path);
    }

    /// <summary>Writes an archive with all its textures.</summary>
    /// <param name="archive">Where.</param>
    /// <param name="rock">The shade of the rock's.</param>
    public static void Textures(string archive, byte rock = 90)
    {
        (string Name, (byte, byte, byte) Color)[] textures =
            [(@"textures\lod\rock", (rock, rock, rock)), (@"textures\bark", (90, 60, 30)), (@"textures\leaves", (40, 120, 30)), (@"textures\landscape\dirt", (200, 100, 50))];
        TestBsa.Write(archive, [.. textures.Select(t => (t.Name + ".dds", Dds(t.Color))), .. textures.Select(t => (t.Name + "_n.dds", Dds((128, 128, 255))))]);
    }

    /// <summary>An opaque texture of one colour.</summary>
    public static byte[] Dds((byte Red, byte Green, byte Blue) color)
    {
        var bytes = DistantWorld.Dds(0xFF);
        for (var at = 128; at < bytes.Length; at += 4)
        {
            (bytes[at], bytes[at + 1], bytes[at + 2]) = (color.Blue, color.Green, color.Red);
        }
        return bytes;
    }

    private static byte[] Mesh(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", "skyrimse", "lod", name));

    // from cell 0, 0, 16 cells to a side, levels 4 to 8
    private static byte[] Tree()
    {
        var bytes = new byte[16];
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), 16);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), 4);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(12), 8);
        return bytes;
    }

    private static Cell Ground(SkyrimMod mod, (LandscapeTexture Dirt, Static Rock, Tree Tree) of, int x, float rockAt) => new(mod)
    {
        Grid = new CellGrid { Point = new P2Int(x, 0) },
        Landscape = new Landscape(mod)
        {
            VertexHeightMap = new LandscapeVertexHeightMap { Offset = 10, HeightMap = new Array2d<sbyte>(new P2Int(33, 33), 0) },
            Layers = [.. Enum.GetValues<Quadrant>().Select(q => new BaseLayer { Header = new LayerHeader { Texture = of.Dirt.ToLink<ILandscapeTextureGetter>(), Quadrant = q, LayerNumber = ushort.MaxValue } })],
        },
        Temporary = [Placed(mod, of.Rock.ToNullableLink<IPlaceableObjectGetter>(), (x * 4096) + rockAt, 1000), Placed(mod, of.Tree.ToNullableLink<IPlaceableObjectGetter>(), (x * 4096) + 3000, 3000)],
    };

    private static PlacedObject Placed(SkyrimMod mod, IFormLinkNullable<IPlaceableObjectGetter> of, float x, float y) =>
        new(mod) { Base = of, MajorRecordFlagsRaw = VisibleWhenDistant, Placement = new Placement { Position = new P3Float(x, y, 80) } };
}
