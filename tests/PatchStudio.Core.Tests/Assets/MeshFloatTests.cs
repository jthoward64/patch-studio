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
    public void AMeshFloatIsReadFromExtraDataAttachedToANodeByNameInAnyCase()
    {
        using var tree = new TempTree();
        tree.Dir("game/Data/Meshes/Shoes");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        Write(tree.Path("game/Data/Meshes/Shoes/Heels.nif"), ("HHS", 7.5f, true), ("Other", 3, true));
        Write(tree.Path("game/Data/Meshes/Shoes/Loose.nif"), ("HHS", 9, false));
        System.IO.File.WriteAllText(tree.Path("game/Data/Meshes/Shoes/Broken.nif"), "not a mesh");
        tree.File("plugins.txt", "*Fallout4.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));

        modlist.MeshFloat("Meshes/Shoes/Heels.nif", "hhs").ShouldBe(7.5f);
        modlist.MeshFloat("Meshes\\Shoes\\Heels.nif", "Other").ShouldBe(3f);
        modlist.MeshFloat("Meshes/Shoes/Heels.nif", "HH_OFFSET").ShouldBeNull();
        modlist.MeshFloat("Meshes/Shoes/Loose.nif", "HHS").ShouldBeNull();
        modlist.MeshFloat("Meshes/Shoes/Broken.nif", "HHS").ShouldBeNull();
        modlist.MeshFloat("Meshes/Shoes/Missing.nif", "HHS").ShouldBeNull();
    }

    // a mesh whose root node carries the floats marked attached; the others sit in the file unreferenced
    private static void Write(string path, params (string Name, float Value, bool Attached)[] floats)
    {
        var nif = new NifFile();
        nif.Create(NiVersion.GetFO4(), withRootNode: true);
        var root = nif.Blocks.OfType<NiNode>().Single();
        root.ExtraDataList ??= new NiBlockRefArray<NiExtraData>();
        foreach (var (name, value, attached) in floats)
        {
            var id = nif.AddBlock(new NiFloatExtraData { Name = new NiStringRef(name), FloatData = value });
            if (attached)
            {
                root.ExtraDataList.AddBlockRef(id);
            }
        }
        using var stream = System.IO.File.Create(path);
        nif.Save(stream);
    }
}
