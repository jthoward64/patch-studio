// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Model.Controls;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Projects.Panels;
using Shouldly;
using static PatchStudio.Tests.Traits.ArmoryProject;

namespace PatchStudio.Tests.Projects;

/// <summary>The layouts that ship.</summary>
public sealed class LayoutPresetTests
{
    [Fact]
    public Task ThePreviewsPresetTabsTheOtherPanelsWithTheRecordsAndShowsWhatEachSexWearsSideBySideLinked() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var factory = new ProjectDockFactory(project);

        var layout = factory.Preset(LayoutLibrary.PreviewsPreset);
        factory.InitLayout(layout);

        var docks = ProjectDockFactory.Dockables(layout).OfType<IToolDock>().ToList();
        docks.Single(d => d.Id == "RecordList").VisibleDockables!.Select(p => p.Id).ShouldBe(["Records", "Layers", "Inspector", "Previews", "Model", "Texture", "References"]);
        var meshes = ProjectDockFactory.Dockables(layout).OfType<Mesh3DPanel>().ToList();
        meshes.Select(m => m.Id).ShouldBe(["Mesh3D", "Mesh3D:2"]);
        var views = meshes.Select(m => m.Context.ShouldBeOfType<Mesh3DViewModel>()).ToList();
        views.Select(v => v.Choice).ShouldBe([new MeshChoice(ModelPart.Addon, MaleFemaleGender.Female, null), new MeshChoice(ModelPart.Addon, MaleFemaleGender.Male, null)]);
        views.ShouldAllBe(v => v.LinkCamera);
        LayoutLibrary.PresetName(LayoutLibrary.PreviewsPreset).ShouldBe(Resources.Strings.LayoutPreviews);
    });
}
