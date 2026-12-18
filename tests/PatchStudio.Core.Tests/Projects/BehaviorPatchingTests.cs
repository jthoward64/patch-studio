// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>Which behavior patches a Pandora layer applies, kept with the project.</summary>
public sealed class BehaviorPatchingTests
{
    [Fact]
    public void ItIsSavedAndReadBackAlsoBesideTheRunAndNothingSetStaysAPandoraLayer()
    {
        using var tree = new TempTree();
        var set = new BehaviorPatching { Off = ["b & <c>", "a"], Order = ["z", "a"] };
        var run = new LayerRun(ToolGenerator.Of(ToolKind.Pandora), "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (patching, ran) in new (BehaviorPatching, LayerRun?)[] { (set, run), (set, null), (BehaviorPatching.Default, null), (new() { Order = [] }, run) })
        {
            var folder = tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("m", "Behaviors", EspWriter.Id) { Behaviors = patching, Run = ran }], [new LayerItem("m")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Behaviors, read.Layers[0].Run?.Built, read.Layers[0].TakesEdits).ShouldBe((patching, ran?.Built, false));
        }
    }

    [Fact]
    public void TheOrderCountsForPatchesAppliedInItButNotForThoseLeftOut()
    {
        var set = new BehaviorPatching { Off = ["a", "b"], Order = ["c", "d"] };

        set.ShouldBe(set with { Off = ["B", "A"] });
        set.ShouldNotBe(set with { Off = ["a"] });
        set.ShouldNotBe(set with { Order = ["d", "c"] });
        set.ShouldNotBe(set with { Order = null });
    }
}
