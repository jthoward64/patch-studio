// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>How a DynDOLOD layer makes distant detail, kept with the project.</summary>
public sealed class LodSettingsTests
{
    [Fact]
    public void TheyAreSavedAndReadBackAlsoBesideTheRunAndNothingSetStaysADynDolodLayer()
    {
        using var tree = new TempTree();
        var set = new LodSettings
        {
            Quality = "High",
            Worlds = ["Tamriel", "Other"],
            Options = new Dictionary<string, string> { ["DoGrass"] = "1", ["Odd & <name>"] = "" },
            TexGen = new Dictionary<string, string> { ["Billboards"] = "0" },
            Rules = ["tree,Level0", "/,Static LOD4"],
        };
        var run = new LayerRun(ToolGenerator.Of(ToolKind.DynDolod), "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (settings, ran) in new (LodSettings, LayerRun?)[] { (set, run), (set, null), (LodSettings.Default, null), (new() { Worlds = [], Rules = [] }, run) })
        {
            var folder = tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("m", "Detail", EspWriter.Id) { Settings = settings, Run = ran }], [new LayerItem("m")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Settings, read.Layers[0].Run?.Built, read.Layers[0].TakesEdits).ShouldBe((settings, ran?.Built, false));
        }
    }

    [Fact]
    public void TheOrderCountsForRulesButNotForWorlds()
    {
        var set = new LodSettings { Worlds = ["A", "B"], Rules = ["a", "b"] };

        set.ShouldBe(set with { Worlds = ["b", "a"] });
        set.ShouldNotBe(set with { Worlds = ["A"] });
        set.ShouldNotBe(set with { Worlds = null });
        set.ShouldNotBe(set with { Rules = ["b", "a"] });
        set.ShouldNotBe(set with { TexGen = new Dictionary<string, string> { ["Billboards"] = "0" } });
    }
}
