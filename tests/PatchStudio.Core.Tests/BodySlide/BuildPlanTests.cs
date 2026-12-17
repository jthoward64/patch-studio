// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>What BodySlide layers come to together.</summary>
public sealed class BuildPlanTests : IDisposable
{
    private static readonly OutfitId Dress = new("a.osp", "Dress");
    private static readonly OutfitId DressMen = new("b.osp", "Dress");
    private static readonly OutfitId Boots = new("a.osp", "Boots");
    private readonly BodySlideMods _mods = new();

    public BuildPlanTests()
    {
        _mods.Shape("Mod", "Shape/shape.nif");
        _mods.Sets("Mod", "a.osp", BodySlideMods.Set("Dress", "dress", Zap("Belt") + Zap("Hood")) + BodySlideMods.Set("Boots", "boots"));
        _mods.Sets("Mod", "b.osp", BodySlideMods.Set("Dress", "DRESS"));
        _mods.Group("Mod", "Women", "Boots");
        _mods.Group("Mod", "All", "Boots", "Dress");
        _mods.Preset("Mod", "Slim");
        _mods.Preset("Mod", "Curvy");
    }

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void TheTopmostLayerThatChoosesAFileHasItBuiltAndEachIsBuiltOnce()
    {
        var plan = Plan(Layer("low", "Slim", ["Women"], [Dress]), Layer("high", "Curvy", [], [Boots], morphs: true));

        plan.Problems.ShouldBeEmpty();
        plan.Builds.Select(b => (b.Layer, b.Outfit.Id, b.Preset.Id.Name, b.Morphs)).ShouldBe([("high", Boots, "Curvy", true), ("low", Dress, "Slim", false)]);
        plan.Builds[0].Files.ShouldBe(["meshes/boots_0.nif", "meshes/boots_1.nif", "meshes/boots.tri"]);
    }

    [Fact]
    public void AnotherOutfitForTheSameFileInALayerAboveTakesItsPlace() =>
        Plan(Layer("low", "Slim", [], [Dress]), Layer("high", "Slim", [], [DressMen])).Builds.ShouldHaveSingleItem().Outfit.Id.ShouldBe(DressMen);

    [Fact]
    public void OutfitsOfAGroupThatWriteOneFileAreTiedUntilOneIsChosenByItself()
    {
        var tied = Plan(Layer("l", "Slim", ["All"], []));

        tied.Builds.ShouldHaveSingleItem().Outfit.Id.ShouldBe(Boots);
        tied.Problems.ShouldHaveSingleItem().ShouldBeOfType<OutfitsTied>().Outfits.Select(o => o.Id).ShouldBe([Dress, DressMen], ignoreOrder: true);

        var settled = Plan(Layer("l", "Slim", ["All"], [DressMen]));

        settled.Problems.ShouldBeEmpty();
        settled.Builds.Select(b => b.Outfit.Id).ShouldBe([Boots, DressMen]);
    }

    [Fact]
    public void WhatALayerCannotBuildIsNotBuiltAsALayerBelowHasIt()
    {
        var plan = Plan(Layer("low", "Slim", ["Women"], []), Layer("high", null, ["Women"], []));

        plan.Builds.ShouldBeEmpty();
        plan.Problems.ShouldBe([new NoPreset("high")]);
    }

    [Fact]
    public void WhatTheModlistHasNoLongerIsNamed()
    {
        var gone = new OutfitId("a.osp", "Hat");
        var plan = Plan(Layer("l", "Gone", ["Men", "Women"], [gone]));

        plan.Builds.ShouldBeEmpty();
        plan.Problems.ShouldBe([new PresetGone("l", new PresetId("Gone.xml", "Gone")), new GroupGone("l", "Men"), new OutfitGone("l", gone)]);
    }

    [Fact]
    public void AnOutfitWithoutItsMeshIsNotBuiltAndOneWithoutSliderDataIsWithAWarning()
    {
        _mods.Sets("Mod", "c.osp", BodySlideMods.Set("No mesh", "c").Replace("shape.nif", "gone.nif", StringComparison.Ordinal)
            + BodySlideMods.Set("No data", "d", """<Slider name="Waist"><Data target="S">Gone.osd\Waist</Data></Slider>"""));

        var plan = Plan(Layer("l", "Slim", [], [new("c.osp", "No mesh"), new("c.osp", "No data")]));

        plan.Builds.ShouldHaveSingleItem().Outfit.Id.Name.ShouldBe("No data");
        plan.Problems.Select(p => (p.GetType(), p.Stops)).ShouldBe([(typeof(MeshGone), true), (typeof(SlidersGone), false)], ignoreOrder: true);
    }

    [Fact]
    public void TheZapsTheUserSetGoWithTheLayersOutfitAndOnesItLacksAreLeftOut()
    {
        var layer = Layer("l", "Slim", [], [Dress, Boots]);
        layer = layer with
        {
            Outfits = layer.Outfits! with { Zaps = new Dictionary<OutfitId, IReadOnlyDictionary<string, bool>> { [Dress] = new Dictionary<string, bool> { ["Belt"] = true, ["Gone"] = true } } },
        };

        var builds = Plan(layer).Builds;

        builds.First(b => b.Outfit.Id == Dress).Zaps.ShouldBe(new Dictionary<string, bool> { ["Belt"] = true });
        builds.First(b => b.Outfit.Id == Boots).Zaps.ShouldBeEmpty();
    }

    [Fact]
    public void LayersOfOtherKindsAreNoPartOfIt()
    {
        var plan = Plan(new RulesLayer("records", "Records", EspWriter.Id));

        plan.Builds.ShouldBeEmpty();
        plan.Problems.ShouldBeEmpty();
    }

    private BuildPlan Plan(params RulesLayer[] layers) => BuildPlan.Of(_mods.Read(), layers);

    private static RulesLayer Layer(string id, string? preset, string[] groups, OutfitId[] outfits, bool morphs = false) => new(id, id, EspWriter.Id)
    {
        Outfits = new OutfitChoices { Groups = groups.ToHashSet(), Outfits = outfits.ToHashSet(), Preset = preset is null ? null : new PresetId($"{preset}.xml", preset), Morphs = morphs },
    };

    private static string Zap(string name) => $"""<Slider name="{name}" zap="true"><Data target="S" local="true">shape.nif\{name}</Data></Slider>""";
}
