// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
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
    public void EveryMemberOfAModlistIsRecordedAsReadBesidesThoseLeftFree() =>
        Unrecorded(typeof(InputRecorder)).Select(m => m.Name)
            .ShouldBe(["get_Release", "get_Language", "get_MeshShape", "get_OffersMissing", "EditScriptFiles", "OpenEditScript"], ignoreOrder: true);

    [Fact]
    public void EveryDataFileAPatcherAsksAboutIsRecorded() =>
        Unrecorded(typeof(PatcherFiles)).Where(m => m is { IsFinal: false } && m.GetParameters().Any(p => p.Name is "path" or "mesh" or "folder")).Select(m => m.Name).ShouldBeEmpty();

    [Fact]
    public void AModlistWithFilesOverlaidStillFindsFormsRecordsAndPlacements()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("IronSword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["a_KID.ini"] = "a";
        modlist.Files["meshes/b.nif"] = "b";
        IModlistContext context = OverlaidFiles.Written(modlist, new Dictionary<string, byte[]> { ["meshes/c.nif"] = "c"u8.ToArray() });

        context.FormsNamed("IronSword").ShouldBe([sword.FormKey]);
        context.Record(sword.FormKey, "Weapon")!.FormKey.ShouldBe(sword.FormKey);
        context.IsRecordType(sword.FormKey, "Weapon").ShouldBe(true);
        context.FileExists("meshes/b.nif").ShouldBeTrue();
        context.FileExists("Meshes\\C.nif").ShouldBeTrue();
        context.IsLoose("meshes/c.nif").ShouldBeTrue();
        context.FilesUnder("meshes").ShouldBe(["meshes/b.nif", "meshes/c.nif"], ignoreOrder: true);
        using var read = new StreamReader(context.OpenFile("meshes/c.nif")!);
        read.ReadToEnd().ShouldBe("c");
    }

    private static IEnumerable<MethodInfo> Unrecorded(Type recorder)
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var recorded = recorder.GetMethods(Declared).Select(m => m.GetBaseDefinition()).ToHashSet();
        return typeof(ForwardedModlist).GetMethods(Declared).Where(m => !recorded.Contains(m));
    }
}
