// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>How an EasyLODF4 layer makes its files, kept with the project.</summary>
public sealed class EasyLodF4SettingsTests
{
    private static readonly EasyLodF4Settings Set = new()
    {
        Worlds = ["Commonwealth", "DLC03FarHarbor"],
        Terrain = false,
        Objects = false,
        Generated = false,
        Detail = GeneratedDetail.Maximum,
        TextureSize = 0,
        Grass = false,
        GrassSpacing = 128,
        GrassFullness = 1.5,
        GrassHeight = 0.75,
        GrassCarpet = false,
        GrassDebris = true,
        Save = @"C:\Saves\Save 1 & <2>.fos",
        Settlements = false,
    };

    [Fact]
    public void TheyAreSavedAndReadBackAlsoBesideTheRun()
    {
        using var tree = new TempTree();
        var run = new LayerRun(ToolGenerator.Of(ToolKind.EasyLodF4), "1", new Dictionary<string, object> { [LayerRun.BuiltSetting] = "b1" }, DateTimeOffset.UnixEpoch);
        foreach (var (settings, ran) in new (EasyLodF4Settings, LayerRun?)[] { (Set, run), (Set, null), (EasyLodF4Settings.Default, null), (new() { Worlds = [] }, run) })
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
        Set.ShouldBe(Set with { Worlds = ["dlc03farharbor", "commonwealth"] });
        var start = EasyLodF4Settings.Default;
        foreach (var property in typeof(EasyLodF4Settings).GetProperties().Where(p => p.CanWrite && p.DeclaringType == typeof(EasyLodF4Settings)))
        {
            var other = start with { };
            property.SetValue(other, property.GetValue(Set));
            other.ShouldNotBe(start, property.Name);
        }
    }
}
