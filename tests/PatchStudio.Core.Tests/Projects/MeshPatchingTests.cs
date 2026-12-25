// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>How a PGPatcher layer patches meshes, kept with the project.</summary>
public sealed class MeshPatchingTests
{
    private static MeshPatching Patching => new()
    {
        Options = Enum.GetValues<MeshOption>().Index().ToDictionary(o => o.Item, o => o.Index % 2 == 0),
        Only = [],
        Never = [@"*\trees\*", "a & b <c>"],
        Mods = [new("Low", ModPlace.Above, "High & \"Co\""), new("Off", ModPlace.Ignored), new("A", ModPlace.Below, "B")],
    };

    [Fact]
    public void ItIsSavedAndReadBackAlsoBesideTheRunAndNothingSetStaysAPgPatcherLayer()
    {
        using var tree = new TempTree();
        var run = new LayerRun(ToolGenerator.Of(ToolKind.PgPatcher), "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (patching, ran) in new (MeshPatching, LayerRun?)[] { (Patching, run), (Patching, null), (MeshPatching.Default, null), (MeshPatching.Default, run) })
        {
            var folder = tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("m", "Meshes", EspWriter.Id) { Settings = patching, Run = ran }], [new LayerItem("m")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Settings, read.Layers[0].Run?.Built, read.Layers[0].TakesEdits).ShouldBe((patching, ran?.Built, false));
        }
    }

    [Fact]
    public void EachDifferenceCounts()
    {
        MeshPatching[] others =
        [
            Patching with { Options = new Dictionary<MeshOption, bool>() },
            Patching with { Only = null },
            Patching with { Never = [] },
            Patching with { Never = null },
            Patching with { Mods = [.. Patching.Mods.Reverse()] },
        ];

        others.ShouldAllBe(o => o != Patching);
        Patching.ShouldBe(Patching);
    }
}
