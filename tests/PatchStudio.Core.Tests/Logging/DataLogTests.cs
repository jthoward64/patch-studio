// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Logging;

[Collection(GlobalLog.Name)]
public sealed class DataLogTests
{
    [Fact]
    public void LoadingAModlistsDataSaysWhatItHoldsAndWhichPluginsItLeftOut()
    {
        using var tree = new TempTree();
        TestPlugins.Write(tree, "game/Data/Skyrim.esm");
        TestPlugins.Write(tree, "Skyrim Special Edition/profiles/P/mods/Armor/Armor.esp", "Skyrim.esm");
        TestPlugins.Write(tree, "Skyrim Special Edition/profiles/P/mods/Broken/Broken.esp", "Absent.esm");
        tree.File("Skyrim Special Edition/profiles/P/plugins.txt", "*Armor.esp\n*Broken.esp\n");
        TestAmethyst.Profile(tree, "+Broken\n+Armor\n");
        var source = new AmethystProfile(tree.Path(TestAmethyst.Skyrim), "P", tree.Path("config")).Open();

        var (_, logged) = GlobalLog.Capture(() => GameData.Load(source));

        logged.ShouldMatch(@"info Modlist: SkyrimSE data: \d+ layers with 2 mods, \d+ loose files, 2 of 3 plugins active, 0 archives holding 0 files");
        logged.ShouldContain("warn Modlist: Left Broken.esp out of the load order: MasterNotLoaded");
    }

    [Fact]
    public void EachDocumentReadOrWrittenIsLoggedAndOneThatCannotBeReadSaysWhy()
    {
        using var tree = new TempTree();
        var path = tree.Path("Armory");
        var broken = tree.Path("Broken");
        var manifest = tree.File("Broken/project.xml", "<project");

        var (_, logged) = GlobalLog.Capture(() =>
        {
            ProjectFolder.Create(path, Project.Of([]));
            return (ProjectFolder.Load(path), ProjectFolder.Load(broken));
        });

        logged.ShouldContain($"dbug Files: Wrote {Path.Combine(path, "project.xml")}");
        logged.ShouldContain($"dbug Files: Wrote {Path.Combine(path, "layers", "1.xml")}");
        logged.ShouldContain($"dbug Files: Read {Path.Combine(path, "project.xml")}");
        logged.ShouldContain($"warn Files: Could not read {manifest}: NotWellFormed");
        ProjectFolder.Load(tree.Path("Nothing")).Problem.ShouldBe(new PatchStudio.Core.Documents.NotAProject(tree.Path("Nothing")));
    }
}
