// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

/// <summary>A framework opened again while the one before is still open reads an installed file it already read only once that file changes.</summary>
public sealed class InstalledFilesReadOnceTests
{
    [Theory]
    [InlineData("bos", "A_SWAP.ini", "[Forms]\nBench|Stool", "[Forms]\nStool|Bench")]
    [InlineData("spid", "A_DISTR.ini", "Keyword = SPID_A|NONE", "Keyword = SPID_B|NONE")]
    [InlineData("kid", "A_KID.ini", "Keyword = SPID_A|Armor", "Keyword = SPID_B|Armor")]
    public void AnInstalledFileIsOpenedOnceWhileItStaysAsItIsAndAFileNotInstalledEachTime(string patcher, string file, string text, string changed)
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        master.Furniture.AddNew("Bench");
        master.Furniture.AddNew("Stool");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master) { Installs = true };
        modlist.Files[file] = text;
        List<IRuntimeLayer> open = [];
        int Opens()
        {
            open.Add(BuiltPatchers.Open(patcher, modlist).RuntimeLayers.ShouldHaveSingleItem());
            _ = open[^1].Rules.Count;
            return modlist.Opened.GetValueOrDefault(file);
        }

        Opens().ShouldBe(1);
        Opens().ShouldBe(1);
        modlist.Files[file] = changed;
        Opens().ShouldBe(2);
        Opens().ShouldBe(2);
        modlist.Installs = false;
        Opens().ShouldBe(3);
        Opens().ShouldBe(4);
        open.Count.ShouldBe(6);
    }
}
