// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>How a lodlite layer makes its files, kept with the project.</summary>
public sealed class LodliteSettingsTests
{
    private static readonly LodliteSettings Set = new()
    {
        Worlds = ["Tamriel", "DLC2SolstheimWorld"],
        Terrain = false,
        VertexColors = false,
        Trees = false,
        TreeSize = 512,
        Generated = false,
        Atlas = false,
        Stitched = false,
        Map = true,
        Seasons = false,
        LargeReferences = false,
    };

    [Fact]
    public void TheyAreSavedAndReadBackAlsoBesideTheRun()
    {
        using var tree = new TempTree();
        var run = new LayerRun(ToolGenerator.Of(ToolKind.Lodlite), "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (settings, ran) in new (LodliteSettings, LayerRun?)[] { (Set, run), (Set, null), (LodliteSettings.Default, null), (new() { Worlds = [] }, run) })
        {
            var folder = tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("m", "LOD", EspWriter.Id) { Settings = settings, Run = ran }], [new LayerItem("m")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            (read.Layers[0].Settings, read.Layers[0].Run?.Built).ShouldBe((settings, ran?.Built));
        }
    }

    [Fact]
    public void EachSettingCountsAndTheOrderOfWorldsDoesNot()
    {
        Set.ShouldBe(Set with { Worlds = ["dlc2solstheimworld", "tamriel"] });
        var start = LodliteSettings.Default;
        foreach (var property in typeof(LodliteSettings).GetProperties().Where(p => p.CanWrite && p.DeclaringType == typeof(LodliteSettings)))
        {
            var other = start with { };
            property.SetValue(other, property.GetValue(Set));
            other.ShouldNotBe(start, property.Name);
        }
    }
}
