// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class FolderWalkTests
{
    [Fact]
    public void AFoldersOwnFilesComeBeforeItsSubfoldersAndFilesInAnArchiveAreNotListed()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE);
        foreach (var file in new[] { "Rules/A/deep.ini", "Rules/z.ini", "Rules/packed.ini", "Rules/B.ini" })
        {
            modlist.Files[file] = "";
        }
        modlist.Archived.Add("Rules/packed.ini");

        FolderWalk.BreadthFirst(modlist, "Rules").ShouldBe(["Rules/B.ini", "Rules/z.ini", "Rules/A/deep.ini"]);
    }

    [Fact]
    public void AFolderComesBeforeOneWhoseNameGoesOnFromItsOwn()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE);
        foreach (var file in new[] { "Rules/Foo - Patch/a.ini", "Rules/Foo/b.ini", "Rules/foo.d/a.ini", "Rules/Foo/A/z.ini", "Rules/Foo!/B/a.ini" })
        {
            modlist.Files[file] = "";
        }

        FolderWalk.BreadthFirst(modlist, "Rules").ShouldBe(["Rules/Foo/b.ini", "Rules/Foo - Patch/a.ini", "Rules/foo.d/a.ini", "Rules/Foo/A/z.ini", "Rules/Foo!/B/a.ini"]);
    }

    [Fact]
    public void ASkyPatcherFileInAnArchiveDoesNothing()
    {
        const string Rules = "SKSE/Plugins/SkyPatcher/armor/Mine.ini";
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var helmet = master.Armors.AddNew("Helmet");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        modlist.Files[Rules] = $"filterByArmors=Skyrim.esm|{helmet.FormKey.ID:X}:weight=3";
        List<Change> Changes() =>
            [.. BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(modlist.Context(helmet)).Select(e => e.Change)];

        Changes().ShouldBe([new SetField(RecordField.Weight, 3)]);
        modlist.Archived.Add(Rules);
        Changes().ShouldBeEmpty();
    }
}
