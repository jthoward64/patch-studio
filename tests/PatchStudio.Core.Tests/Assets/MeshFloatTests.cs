// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using NiflySharp;
using NiflySharp.Blocks;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class MeshFloatTests
{
    [Fact]
    public void AMeshFloatIsReadFromTheFirstNodeBelowTheRootCarryingItDepthFirstNeverFromTheRoot()
    {
        using var tree = new TempTree();
        tree.Dir("game/Data/Meshes/Shoes");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        Write(tree.Path("game/Data/Meshes/Shoes/Heels.nif"), (Place.Child, "HHS", 7.5f), (Place.Child, "Other", 3), (Place.Root, "Rooted", 1));
        Write(tree.Path("game/Data/Meshes/Shoes/Deep.nif"), (Place.Grandchild, "hhs", 4), (Place.Sibling, "HHS", 6));
        Write(tree.Path("game/Data/Meshes/Shoes/Root.nif"), (Place.Root, "HHS", 9));
        Write(tree.Path("game/Data/Meshes/Shoes/Loose.nif"), (Place.Nowhere, "HHS", 9));
        File.WriteAllText(tree.Path("game/Data/Meshes/Shoes/Broken.nif"), "not a mesh");
        tree.File("plugins.txt", "*Fallout4.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));

        modlist.MeshFloat("Meshes/Shoes/Heels.nif", "hhs").ShouldBe(7.5f);
        modlist.MeshFloat("Meshes\\Shoes\\Heels.nif", "Other").ShouldBe(3f);
        modlist.MeshFloat("Meshes/Shoes/Heels.nif", "Rooted").ShouldBeNull();
        modlist.MeshFloat("Meshes/Shoes/Deep.nif", "HHS").ShouldBe(4f);
        modlist.MeshFloat("Meshes/Shoes/Root.nif", "HHS").ShouldBeNull();
        modlist.MeshFloat("Meshes/Shoes/Loose.nif", "HHS").ShouldBeNull();
        modlist.MeshFloat("Meshes/Shoes/Broken.nif", "HHS").ShouldBeNull();
        modlist.MeshFloat("Meshes/Shoes/Missing.nif", "HHS").ShouldBeNull();
    }

    private enum Place
    {
        Root,
        Child,
        Grandchild,
        Sibling,
        Nowhere,
    }

    // a mesh of a root with a child node, that child with a child of its own, then a second child of the root; each float on one of them or unreferenced
    private static void Write(string path, params (Place Place, string Name, float Value)[] floats)
    {
        var nif = new NifFile();
        nif.Create(NiVersion.GetFO4(), withRootNode: true);
        var root = nif.Blocks.OfType<NiNode>().Single();
        var child = new NiNode { Name = new NiStringRef("Child") };
        var grandchild = new NiNode { Name = new NiStringRef("Grandchild") };
        var sibling = new NiNode { Name = new NiStringRef("Sibling") };
        root.Children.AddBlockRef(nif.AddBlock(child));
        child.Children.AddBlockRef(nif.AddBlock(grandchild));
        root.Children.AddBlockRef(nif.AddBlock(sibling));
        foreach (var (place, name, value) in floats)
        {
            var id = nif.AddBlock(new NiFloatExtraData { Name = new NiStringRef(name), FloatData = value });
            if (place switch { Place.Root => root, Place.Child => child, Place.Grandchild => grandchild, Place.Sibling => sibling, _ => null } is { } node)
            {
                (node.ExtraDataList ??= new NiBlockRefArray<NiExtraData>()).AddBlockRef(id);
            }
        }
        using var stream = File.Create(path);
        nif.Save(stream);
    }
}
