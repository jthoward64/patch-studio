// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>What holds for every kind of layer made to settings, before anything is built.</summary>
public sealed class LayerSettingsTests
{
    private static readonly (ILayerSettings Settings, ToolKind? Tool, FileBuild Built)[] Kinds =
    [
        (OutfitChoices.None, ToolKind.BodySlide, FileBuild.Apart),
        (LipChoices.None, ToolKind.LipGenerator, FileBuild.Apart),
        (VoiceChoices.None, ToolKind.XVaSynth, FileBuild.Apart),
        (MeshPatching.Default, ToolKind.PgPatcher, FileBuild.Together),
        (BehaviorPatching.Default, ToolKind.Pandora, FileBuild.Together),
        (LodSettings.Default, ToolKind.DynDolod, FileBuild.Together),
        (TerrainSettings.Default, ToolKind.XLodGen, FileBuild.Together),
        (GrassSettings.Default, ToolKind.GrassCache, FileBuild.Together),
        (EasyLodF4Settings.Default, ToolKind.EasyLodF4, FileBuild.Together),
        (LodliteSettings.Default, ToolKind.Lodlite, FileBuild.Together),
        (NpcFaceChoices.None, null, FileBuild.Together),
        (new DerivedSettings(DerivedLayer.MergedLists), null, FileBuild.None),
    ];

    [Fact]
    public void EveryKindIsHere() =>
        new[] { typeof(ILayerSettings), typeof(RulesLayer) }.SelectMany(t => t.Assembly.GetTypes()).Where(t => t.IsClass && t.IsAssignableTo(typeof(ILayerSettings)))
            .ShouldBe(Kinds.Select(k => k.Settings.GetType()), ignoreOrder: true);

    [Fact]
    public void ALayerNotBuiltYetSaysWhichToolMakesItAndHowItsFilesAreBuilt()
    {
        foreach (var (settings, tool, built) in Kinds)
        {
            var layer = Layer(settings);

            (layer.Tool, layer.Builds, layer.BuildsWhole, layer.TakesEdits)
                .ShouldBe((tool, built != FileBuild.None, built == FileBuild.Together, built == FileBuild.None), settings.GetType().Name);
        }
        (Layer(null).Tool, Layer(null).Builds, Layer(null).TakesEdits).ShouldBe((null, false, true));
    }

    [Fact]
    public void EachIsReadBackAsItsOwnKindAlsoWithNothingSet()
    {
        using var tree = new TempTree();
        foreach (var (settings, _, _) in Kinds)
        {
            var folder = tree.Path(settings.GetType().Name);
            var project = Of(Layer(settings));
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue(settings.GetType().Name);
            read.Layers.Single().Settings.ShouldBe(settings);
        }
    }

    [Fact]
    public void ALayersSettingsAreReplacedOnlyByOthersOfItsKind()
    {
        var project = Of(Layer(GrassSettings.Default));

        LayerOperations.Choose(project, "l", new GrassSettings { AsInGame = true }).Layers.Single().Settings.ShouldBe(new GrassSettings { AsInGame = true });
        LayerOperations.Choose(project, "l", TerrainSettings.Default).Layers.Single().Settings.ShouldBe(GrassSettings.Default);
        LayerOperations.Choose(Of(Layer(null)), "l", GrassSettings.Default).Layers.Single().Settings.ShouldBeNull();
    }

    private static RulesLayer Layer(ILayerSettings? settings) => new("l", "Layer", EspWriter.Id) { Settings = settings };

    private static Project Of(RulesLayer layer) => new("P", null, [layer], [new LayerItem(layer.Id)]);
}
