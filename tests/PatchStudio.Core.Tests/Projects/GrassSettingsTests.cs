// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class GrassSettingsTests
{
    [Fact]
    public void TheyAreSavedAndReadBackAlsoBesideTheRunAndNothingSetStaysAGrassCacheLayer()
    {
        using var tree = new TempTree();
        var set = new GrassSettings { Worlds = ["Tamriel", "Other"], AsInGame = true, OnGraphicsCard = true };
        var run = new LayerRun(ToolGenerator.Of(ToolKind.GrassCache), "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (settings, ran) in new (GrassSettings, LayerRun?)[] { (set, run), (set, null), (GrassSettings.Default, null), (new() { Worlds = [] }, run) })
        {
            var folder = tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("g", "Grass", EspWriter.Id) { Grass = settings, Run = ran }], [new LayerItem("g")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Grass, read.Layers[0].Terrain, read.Layers[0].Run?.Built, read.Layers[0].TakesEdits).ShouldBe((settings, null, ran?.Built, false));
        }
        set.ShouldBe(set with { Worlds = ["other", "tamriel"] });
        set.ShouldNotBe(set with { Worlds = null });
        set.ShouldNotBe(set with { AsInGame = false });
        set.ShouldNotBe(set with { OnGraphicsCard = false });
    }
}
