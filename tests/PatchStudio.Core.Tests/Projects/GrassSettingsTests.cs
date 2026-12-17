// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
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
        var run = new LayerRun("tool:fasterngio", "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (settings, ran) in new (GrassSettings, LayerRun?)[] { (set, run), (set, null), (GrassSettings.Default, null), (new() { Worlds = [] }, run) })
        {
            var project = new Project("P", null, [new RulesLayer("g", "Grass", EspWriter.Id) { Grass = settings, Run = ran }], [new LayerItem("g")], null);
            ProjectFolder.Save(tree.Path("P"), project);

            var read = ProjectFolder.Load(tree.Path("P")).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Grass, read.Layers[0].Terrain, read.Layers[0].Run?.Built, read.Layers[0].TakesEdits).ShouldBe((settings, null, ran?.Built, false));
        }
        set.ShouldBe(set with { Worlds = ["other", "tamriel"] });
        set.ShouldNotBe(set with { Worlds = null });
        set.ShouldNotBe(set with { AsInGame = false });
        set.ShouldNotBe(set with { OnGraphicsCard = false });
    }
}
