// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>When a tool's layer goes stale: on a change to what the tool says it depends on, and on nothing else.</summary>
public sealed class ToolStalenessTests
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
    private static readonly FormKey Boots = new(ModKey.FromFileName("Base.esm"), 0x800);
    private static readonly ToolReads Meshes = new(false, ["tool/settings.ini", "missing.ini"], ["Meshes"]);

    [Fact]
    public void AToolThatReadsAFolderAndFilesIsStaleOnceOneIsChangedAddedOrGoneAndNotByAnotherPluginOrFile()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var project = Ran(tree, Meshes);
        StaleReason[] Reasons() => [.. Open(tree, project).StalenessOf("t").Reasons];
        Reasons().ShouldBeEmpty();

        // a plugin changed and another added
        Plugin(tree, "Base.esm", "Other name");
        Plugin(tree, "New.esp", "New");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*New.esp\n");
        tree.File($"{Mods}/Base/textures/a.dds", "another");
        Reasons().ShouldBeEmpty();

        var mesh = tree.Path($"{Mods}/Base/meshes/deep/a.nif");
        var time = File.GetLastWriteTimeUtc(mesh);
        File.SetLastWriteTimeUtc(mesh, time.AddSeconds(1));
        Reasons().ShouldBe([StaleReason.Files]);
        File.SetLastWriteTimeUtc(mesh, time);
        Reasons().ShouldBeEmpty();

        tree.File($"{Mods}/Base/meshes/b.nif", "new");
        Reasons().ShouldBe([StaleReason.Files]);
        File.Delete(tree.Path($"{Mods}/Base/meshes/b.nif"));
        Reasons().ShouldBeEmpty();

        tree.File($"{Mods}/Base/missing.ini", "now there");
        Reasons().ShouldBe([StaleReason.Files]);
        File.Delete(tree.Path($"{Mods}/Base/missing.ini"));
        File.Delete(tree.Path($"{Mods}/Base/tool/settings.ini"));
        Reasons().ShouldBe([StaleReason.Files]);
    }

    [Fact]
    public void AFileTheToolReadsThatIsReplacedWhileItRunsMakesItsLayerStale()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var mesh = tree.Path($"{Mods}/Base/meshes/deep/a.nif");
        Ran(tree, Meshes);
        var session = Open(tree, Project.Of([]));

        session.Generate("t", Run(session, Meshes, null, $"echo replaced > '{mesh}'").Step());

        Open(tree, session.Project).StalenessOf("t").Reasons.ShouldBe([StaleReason.Files]);
    }

    [Fact]
    public void AFileALayerBelowHoldsCountsWhereTheToolReads()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var session = Open(tree, Ran(tree, Meshes));
        bool Stale() => session.StalenessOf("t").Stale;
        session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));

        Generate(session, "textures", RunFiles.Made(session.LayerRoot, ("textures/a.dds", "layer")));
        Stale().ShouldBeFalse();
        session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));
        Generate(session, "meshes", RunFiles.Made(session.LayerRoot, ("MESHES/deep/a.nif", "layer")));
        Stale().ShouldBeTrue();
        session.Edit(p => LayerOperations.SetEnabled(p, "meshes", false));
        Stale().ShouldBeFalse();
        session.Edit(p => LayerOperations.SetEnabled(p, "meshes", true));

        session.Rerun("t", Run(session, Meshes, "t").Step());
        Stale().ShouldBeFalse();
        session.Rerun("meshes", RunFiles.Step(RunFiles.Made(session.LayerRoot, ("MESHES/deep/a.nif", "other"))));
        Stale().ShouldBeTrue();
        session.Undo();
        Stale().ShouldBeFalse();
        // a layer above is not read
        session.Edit(p => LayerOperations.Activate(p, "t"));
        Generate(session, "above", RunFiles.Made(session.LayerRoot, ("meshes/deep/a.nif", "above")));
        Stale().ShouldBeFalse();

        ProjectFolder.Save(tree.Path("P"), session.Project);
        Open(tree, ProjectFolder.Load(tree.Path("P")).Unwrap().Project).StalenessOf("t").Stale.ShouldBeFalse();
    }

    [Fact]
    public void EditsBelowAndTheLoadOrderCountOnlyForAToolThatReadsRecords()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        using var other = new TempTree();
        var (meshes, records) = (Open(other, Ran(other, Meshes)), Open(tree, Ran(tree, ToolReads.RecordsAlone)));
        foreach (var session in new[] { meshes, records })
        {
            session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));
            session.Do([new AddRule(new Edit(Boots, new SetName("Edited")))]);
        }

        meshes.StalenessOf("t").Reasons.ShouldBeEmpty();
        records.StalenessOf("t").Reasons.ShouldBe([StaleReason.Records]);
        Plugin(tree, "Base.esm", "Other name");
        Open(tree, records.Project).StalenessOf("t").Reasons.ShouldBe([StaleReason.LoadOrder, StaleReason.Records]);
    }

    [Fact]
    public void AnotherVersionOfTheToolMakesItsLayerStale()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var project = Ran(tree, Meshes);

        Open(tree, project, _ => "1").StalenessOf("t").Stale.ShouldBeFalse();
        Open(tree, project, _ => "2").StalenessOf("t").Reasons.ShouldBe([StaleReason.Generator]);
    }

    [Fact]
    public void AListingOfAFoldersOwnFilesDoesNotCountThoseInFoldersUnderIt()
    {
        using var tree = new TempTree();
        Plugin(tree, "Base.esm", "Boots");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        tree.File($"{Mods}/Base/a.ini", "a");
        tree.File($"{Mods}/Base/meshes/a.nif", "a");
        var reads = new FileReads();
        reads.Listing("", nested: false);
        reads.Listing("meshes\\", nested: false);
        reads.Listing("", nested: true);
        reads.Listings.ShouldBe(["*", "meshes/*", ""], ignoreOrder: true);
        (string Own, string All, string Meshes) Printed()
        {
            var modlist = Open(tree, Project.Of([])).Modlist;
            return (InputFingerprints.Listing(modlist, "*"), InputFingerprints.Listing(modlist, ""), InputFingerprints.Listing(modlist, "meshes/*"));
        }
        var before = Printed();

        tree.File($"{Mods}/Base/meshes/deep/b.nif", "b");

        var after = Printed();
        (after.Own, after.Meshes).ShouldBe((before.Own, before.Meshes));
        after.All.ShouldNotBe(before.All);
    }

    private static Project Ran(TempTree tree, ToolReads reads)
    {
        Plugin(tree, "Base.esm", "Boots");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        tree.File($"{Mods}/Base/meshes/deep/a.nif", "a");
        tree.File($"{Mods}/Base/textures/a.dds", "a");
        tree.File($"{Mods}/Base/tool/settings.ini", "a");
        var session = Open(tree, Project.Of([]));
        var output = Run(session, reads, null);
        session.Generate("t", output.Step());
        return session.Project;
    }

    private static ToolOutput Run(ProjectSession session, ToolReads reads, string? again, string script = "true") =>
        new ToolRunner(session, Path.Combine(Path.GetDirectoryName(session.LayerRoot)!, "cache")).Run(new ShellTool(script, reads: reads), again, cancel: TestContext.Current.CancellationToken);

    private static void Generate(ProjectSession session, string id, LayerFiles files) => session.Generate(id, RunFiles.Step(files));

    private static void Plugin(TempTree tree, string name, string boots)
    {
        var plugin = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        plugin.Armors.Add(new Armor(new FormKey(plugin.ModKey, 0x800), SkyrimRelease.SkyrimSE) { EditorID = "Boots", Name = boots });
        tree.Dir($"{Mods}/Base");
        plugin.WriteToBinary(tree.Path($"{Mods}/Base/{name}"));
    }

    private static ProjectSession Open(TempTree tree, Project project, Func<LayerRun, string?>? version = null) =>
        new(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), project, [], options: SessionOptions.Default with { Layers = tree.Path("layers"), ToolVersion = version });
}
