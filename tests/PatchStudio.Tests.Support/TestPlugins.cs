// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Tests.Support;

public static class TestPlugins
{
    /// <summary>Writes an empty Skyrim plugin with the given masters, named after its file.</summary>
    public static void Write(TempTree tree, string relative, params string[] masters)
    {
        var path = tree.File(relative);
        var mod = new SkyrimMod(ModKey.FromFileName(Path.GetFileName(path)), SkyrimRelease.SkyrimSE);
        foreach (var master in masters)
        {
            mod.ModHeader.MasterReferences.Add(new MasterReference { Master = ModKey.FromFileName(master) });
        }
        mod.WriteToBinary(path, new BinaryWriteParameters { MastersListContent = MastersListContentOption.NoCheck });
    }
}
