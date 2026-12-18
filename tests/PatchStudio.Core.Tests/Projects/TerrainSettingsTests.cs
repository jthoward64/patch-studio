// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>How an xLODGen layer makes distant terrain, kept with the project.</summary>
public sealed class TerrainSettingsTests
{
    [Fact]
    public void TheyAreSavedAndReadBackAlsoBesideTheRunAndNothingSetStaysAnXLodGenLayer()
    {
        using var tree = new TempTree();
        var set = new TerrainSettings { Worlds = ["Tamriel", "Other"], Options = new Dictionary<string, string> { ["TerrainQualityLOD4"] = "1", ["Odd & <name>"] = "" } };
        var run = new LayerRun(ToolGenerator.Of(ToolKind.XLodGen), "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (settings, ran) in new (TerrainSettings, LayerRun?)[] { (set, run), (set, null), (TerrainSettings.Default, null), (new() { Worlds = [] }, run) })
        {
            var folder = tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("m", "Terrain", EspWriter.Id) { Terrain = settings, Run = ran }], [new LayerItem("m")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Terrain, read.Layers[0].Lod, read.Layers[0].Run?.Built, read.Layers[0].TakesEdits).ShouldBe((settings, null, ran?.Built, false));
        }
    }

    [Fact]
    public void TheOrderOfWorldsDoesNotCount()
    {
        var set = new TerrainSettings { Worlds = ["A", "B"] };

        set.ShouldBe(set with { Worlds = ["b", "a"] });
        set.ShouldNotBe(set with { Worlds = ["A"] });
        set.ShouldNotBe(set with { Worlds = null });
    }
}
