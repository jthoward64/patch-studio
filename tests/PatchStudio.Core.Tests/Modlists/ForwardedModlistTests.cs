// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

public sealed class ForwardedModlistTests
{
    [Fact]
    public void EveryMemberOfAModlistIsAnsweredNotLeftToItsDefault()
    {
        var map = typeof(ForwardedModlist).GetInterfaceMap(typeof(IModlistContext));

        map.TargetMethods.Where(m => m.DeclaringType == typeof(IModlistContext)).Select(m => m.Name).ShouldBeEmpty();
    }

    [Fact]
    public void AModlistWithFilesHiddenOrOverlaidStillFindsFormsRecordsAndPlacements()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("IronSword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["a_KID.ini"] = "a";
        modlist.Files["meshes/b.nif"] = "b";
        tree.File("out/meshes/c.nif", "c");

        IModlistContext[] wrapped = [new HiddenFiles(modlist, ["A_KID.ini"]), new ExportOverlay(modlist, tree.Path("out"), ["meshes/c.nif"])];

        foreach (var context in wrapped)
        {
            context.FormsNamed("IronSword").ShouldBe([sword.FormKey]);
            context.Record(sword.FormKey, "Weapon")!.FormKey.ShouldBe(sword.FormKey);
            context.IsRecordType(sword.FormKey, "Weapon").ShouldBe(true);
            context.FileExists("meshes/b.nif").ShouldBeTrue();
        }
        wrapped[0].FileExists("a_kid.ini").ShouldBeFalse();
        wrapped[0].OpenFile("a_KID.ini").ShouldBeNull();
        wrapped[0].FilesUnder("").ShouldBe(["meshes/b.nif"]);
        wrapped[1].FileExists("Meshes\\C.nif").ShouldBeTrue();
        wrapped[1].IsLoose("meshes/c.nif").ShouldBeTrue();
        wrapped[1].FilesUnder("meshes").ShouldBe(["meshes/b.nif", "meshes/c.nif"], ignoreOrder: true);
        using var read = new StreamReader(wrapped[1].OpenFile("meshes/c.nif")!);
        read.ReadToEnd().ShouldBe("c");
    }
}
