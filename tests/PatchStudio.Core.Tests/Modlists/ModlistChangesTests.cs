// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

/// <summary>What changed in a modlist while a project is open on it.</summary>
public sealed class ModlistChangesTests
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
    private const string Order = "+Extra\n+Base\n";

    [Fact]
    public void AnUnchangedModlistHasNoChangesHoweverMuchOfItWasRead()
    {
        using var tree = new TempTree();
        var session = Open(tree);
        session.Modlist.FileExists("meshes/a.nif").ShouldBeTrue();
        InputFingerprints.Listing(session.Modlist, "").ShouldNotBeEmpty();

        session.ReadAgain(TestAmethyst.Profile(tree, Order)).Changes.Any.ShouldBeFalse();
    }

    [Fact]
    public void ModsSwitchedMovedAndInstalledAreNamedWithTheFilesTheyChange()
    {
        using var tree = new TempTree();
        var session = Open(tree);

        var moved = session.ReadAgain(TestAmethyst.Profile(tree, "+Base\n+Extra\n")).Changes;
        (moved.ModsMoved, moved.Mods.Count, moved.Plugins.Count, moved.PluginsMoved).ShouldBe((true, 0, 0, false));
        moved.Files.ShouldBe(["meshes/a.nif"]);

        tree.File($"{Mods}/New/textures/n.dds", "n");
        var switched = session.ReadAgain(TestAmethyst.Profile(tree, "+New\n-Extra\n+Base\n")).Changes;
        switched.Mods.ShouldBe(["Extra", "New"], ignoreOrder: true);
        switched.ModsMoved.ShouldBeFalse();
        switched.Files.ShouldBe(["meshes/a.nif", "textures/n.dds"]);
    }

    [Fact]
    public void PluginsChangedSwitchedAndMovedAreNamedAndOneWhoseMastersChangedIsReadAgain()
    {
        using var tree = new TempTree();
        var session = Open(tree);
        ModlistChanges Changes() => session.ReadAgain(TestAmethyst.Profile(tree, Order)).Changes;

        Loads(tree, "*Base.esm\n*B.esp\n*A.esp\n");
        var moved = Changes();
        (moved.PluginsMoved, moved.Plugins.Count, moved.Files.Count).ShouldBe((true, 0, 0));

        Loads(tree, "*Base.esm\n*A.esp\nB.esp\n");
        Changes().Plugins.ShouldBe([ModKey.FromFileName("B.esp")]);

        Loads(tree, "*Base.esm\n*A.esp\n*B.esp\n");
        Plugin(tree, "A.esp", "Gone.esm");
        // it no longer loads, its new master being absent
        Changes().Plugins.ShouldBe([ModKey.FromFileName("A.esp")]);
        Plugin(tree, "A.esp", "Base.esm", "B.esp");
        Loads(tree, "*Base.esm\n*B.esp\n*A.esp\n");
        var changed = Changes();
        (changed.PluginsMoved, changed.Files.Count).ShouldBe((true, 0));
        changed.Plugins.ShouldBe([ModKey.FromFileName("A.esp")]);
    }

    [Fact]
    public void AFileReadIsAChangeOnceItIsWrittenAndTheProjectsOwnExportNeverIs()
    {
        using var tree = new TempTree();
        var session = Open(tree);
        session.Modlist.OpenFile("meshes/a.nif")!.Dispose();
        session.Generate("files", RunFiles.Step(RunFiles.Made(session.LayerRoot, ("meshes/a.nif", "made"), ("textures/b.dds", "made"))));

        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(tree.Path($"{Mods}/Out"))).Problems.ShouldBeEmpty();
        session.ReadAgain(TestAmethyst.Profile(tree, "+Out\n" + Order)).Changes.Any.ShouldBeFalse();

        tree.File($"{Mods}/Extra/meshes/a.nif", "written since");
        session.ReadAgain(TestAmethyst.Profile(tree, "+Out\n" + Order)).Changes.Files.ShouldBe(["meshes/a.nif"]);
    }

    private static ProjectSession Open(TempTree tree)
    {
        Plugin(tree, "Base.esm");
        Plugin(tree, "A.esp", "Base.esm");
        Plugin(tree, "B.esp", "Base.esm");
        tree.File($"{Mods}/Base/meshes/a.nif", "base");
        tree.File($"{Mods}/Extra/meshes/a.nif", "extra");
        Loads(tree, "*Base.esm\n*A.esp\n*B.esp\n");
        return ProjectSession.Open(TestAmethyst.Profile(tree, Order), Project.New("Out", null), tree.Path("project"), [], options: SessionOptions.Default);
    }

    private static void Loads(TempTree tree, string plugins) => tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", plugins);

    private static void Plugin(TempTree tree, string name, params string[] masters)
    {
        var plugin = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        var list = plugin.FormLists.AddNew("List");
        list.Items.AddRange(masters.Select(m => new FormLink<ISkyrimMajorRecordGetter>(new FormKey(ModKey.FromFileName(m), 0x800))));
        tree.Dir($"{Mods}/Base");
        plugin.WriteToBinary(tree.Path($"{Mods}/Base/{name}"));
    }
}
