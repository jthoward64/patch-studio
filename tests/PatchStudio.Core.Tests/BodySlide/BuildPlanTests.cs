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
    public void AnOutfitPickedWinsWhereItAloneIsPickedAndAnotherCanBePickedLater()
    {
        var (data, all) = (_mods.Read(), (OutfitChoices)Layer("l", "Slim", ["All"], []).Settings!);

        Ties.Pick(data, all, new HashSet<OutfitId> { Dress, DressMen }).ShouldBeSameAs(all);
        Ties.Pick(data, all, new HashSet<OutfitId> { Boots }).ShouldBeSameAs(all);
        Ties.Pick(data, all with { Groups = new HashSet<string> { "Women" } }, new HashSet<OutfitId> { Dress }).Outfits.ShouldBeEmpty();
        var picked = Ties.Pick(data, all, new HashSet<OutfitId> { Dress, Boots });
        picked.Outfits.ShouldBe([Dress]);
        Ties.Pick(data, picked, new HashSet<OutfitId> { Dress }).ShouldBeSameAs(picked);
        Ties.Pick(data, picked, new HashSet<OutfitId> { DressMen }).Outfits.ShouldBe([DressMen]);
    }

    [Fact]
    public void ASharedFileKeepsAllItsOutfitsOnceOneIsPicked()
    {
        var (data, all) = (_mods.Read(), (OutfitChoices)Layer("l", "Slim", ["All"], []).Settings!);

        var tie = Ties.Shared(data, "l", all).ShouldHaveSingleItem();
        Ties.Winner(all, tie).ShouldBeNull();
        var settled = Ties.Settle(all, tie, Dress);
        var after = Ties.Shared(data, "l", settled).ShouldHaveSingleItem();
        after.Outfits.Select(o => o.Id).ShouldBe([Dress, DressMen], ignoreOrder: true);
        Ties.Winner(settled, after)!.Id.ShouldBe(Dress);
        Ties.Settle(settled, after, DressMen).Outfits.ShouldBe([DressMen]);
        Ties.Winner(all with { Outfits = new HashSet<OutfitId> { Dress, DressMen } }, after).ShouldBeNull();
        Ties.Shared(data, "l", all with { Groups = new HashSet<string> { "Women" } }).ShouldBeEmpty();
    }

    [Fact]
    public void AWinnerGoesWithTheLastGroupThatHasIt()
    {
        var data = _mods.Read();

        Ties.Grouped(data, (OutfitChoices)Layer("l", "Slim", ["Women"], [Dress, Boots]).Settings!).Outfits.ShouldBe([Boots]);
        var kept = (OutfitChoices)Layer("l", "Slim", ["All"], [Dress]).Settings!;
        Ties.Grouped(data, kept).ShouldBeSameAs(kept);
    }

    [Theory]
    [InlineData(null, null, true, "HIMBO Hat")]
    [InlineData(null, null, false, null)]
    [InlineData(BodyType.Himbo, null, false, "HIMBO Hat")]
    [InlineData(BodyType.Unp, null, true, null)]
    // two mods have one for it
    [InlineData(BodyType.ThreeBA, null, false, null)]
    [InlineData(BodyType.ThreeBA, null, true, "3BA Fur Hat")]
    // both of one mod
    [InlineData(BodyType.Cbbe, null, true, null)]
    [InlineData(BodyType.Cbbe, true, false, "CBBE Hat (Physics)")]
    [InlineData(BodyType.Cbbe, false, false, "CBBE Hat")]
    // physics does not have one mod win over another
    [InlineData(BodyType.ThreeBA, true, false, null)]
    [InlineData(BodyType.ThreeBA, true, true, "3BA Fur Hat")]
    public void ATieIsSettledByBodyThenPhysicsWithinAModThenModOrder(BodyType? body, bool? physics, bool order, string? winner)
    {
        _mods.Sets("Mod", "low.osp", string.Concat(new List<string> { "CBBE Hat", "CBBE Hat (Physics)", "3BA Hat SMP" }.Select(n => BodySlideMods.Set(n, "hat"))));
        _mods.Sets("Mid", "mid.osp", BodySlideMods.Set("3BA Fur Hat", "hat"));
        _mods.Sets("High", "high.osp", BodySlideMods.Set("HIMBO Hat", "hat"));
        var data = _mods.Load("+High\n+Mid\n+Mod\n");
        var outfits = BodySlideData.Read(data);
        var tie = new OutfitsTied("l", "meshes/hat", [.. outfits.Outfits.Where(o => o.Output == "meshes/hat")]);

        tie.Outfits.Count.ShouldBe(5);
        Ties.By(data, outfits.Folder, [tie], new(body, physics, order)).Select(t => t.Winner.Name).ShouldBe(winner is null ? [] : [winner]);
    }

    [Theory]
    [InlineData("CBBE Vanilla - Body (Physics)", true)]
    [InlineData("Dress_HDT-SMP", true)]
    [InlineData("Darlene_Jacket_Phy", true)]
    [InlineData("Dress HDTSMP", true)]
    [InlineData("Robes NoHDT", false)]
    [InlineData("Robes (No Physics)", false)]
    [InlineData("Robes non-physics", false)]
    [InlineData("Metaphysics Robes", null)]
    [InlineData("Dress", null)]
    public void AnOutfitsNameTellsItsPhysics(string name, bool? physics)
    {
        OutfitPhysics.Of(new("a.osp", name)).ShouldBe(physics);
        OutfitPhysics.Of(new($"SMP/{name}.osp", "Dress")).ShouldBe(physics);
    }

    [Fact]
    public void ABodyTypeHasItsOutfitsBuiltThoughNoGroupHasThemAndSharesFilesAsGroupsDo()
    {
        _mods.Sets("Mod", "c.osp", BodySlideMods.Set("CBBE Hat", "hat") + BodySlideMods.Set("CBBE Boots", "boots") + BodySlideMods.Set("HIMBO Hat", "hat"));
        var data = _mods.Read();
        var cbbe = new OutfitChoices { Bodies = new HashSet<BodyType> { BodyType.Cbbe }, Preset = new("Slim.xml", "Slim") };
        BuildPlan Built(OutfitChoices choices) => BuildPlan.Of(data, [new RulesLayer("l", "l", EspWriter.Id) { Settings = choices }]);

        data.Bodies.ShouldBe([BodyType.Cbbe, BodyType.Himbo]);
        Built(cbbe).Problems.ShouldBeEmpty();
        Built(cbbe).Builds.Select(b => b.Outfit.Id.Name).ShouldBe(["CBBE Boots", "CBBE Hat"]);

        var women = cbbe with { Groups = new HashSet<string> { "Women" } };
        var tie = Built(women).Problems.ShouldHaveSingleItem().ShouldBeOfType<OutfitsTied>();
        tie.Outfits.Select(o => o.Id.Name).ShouldBe(["Boots", "CBBE Boots"], ignoreOrder: true);
        var settled = Ties.Settle(women, tie, new("c.osp", "CBBE Boots"));
        Built(settled).Problems.ShouldBeEmpty();
        Ties.Grouped(data, settled).ShouldBeSameAs(settled);
        Ties.Grouped(data, settled with { Bodies = new HashSet<BodyType>() }).Outfits.ShouldBeEmpty();
        CustomOutfits.SettingsOf(new("P", null, [new("l", "l", EspWriter.Id) { Settings = cbbe }], [new LayerItem("l")]), data, new("c.osp", "CBBE Hat")).Preset.ShouldBe(cbbe.Preset);

        Built(cbbe with { Bodies = new HashSet<BodyType> { BodyType.Unp } }).Problems.ShouldBe([new BodyGone("l", BodyType.Unp)]);
        Built(cbbe with { Preset = null }).Problems.OfType<NoPreset>().ShouldHaveSingleItem();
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
    public void ACustomLayerBuildsEachOutfitItsOwnWayOverTheLayerBelow()
    {
        var custom = Custom("high", (Dress, new()
        {
            Preset = new("Curvy.xml", "Curvy"),
            Morphs = true,
            Sliders = new Dictionary<string, SliderValue> { ["Waist"] = new(null, 70), ["Arms"] = new(5, 6) },
            Zaps = new Dictionary<string, bool> { ["Belt"] = true, ["Gone"] = true },
        }));
        _mods.File("Mod", "SliderPresets/Curvy.xml", """<SliderPresets><Preset name="Curvy"><SetSlider name="Waist" size="both" value="40"/></Preset></SliderPresets>""");

        var plan = Plan(Layer("low", "Slim", ["Women"], [Dress]), custom);

        plan.Problems.ShouldBeEmpty();
        plan.Builds.Select(b => (b.Layer, b.Outfit.Id, b.Preset.Id.Name, b.Morphs)).ShouldBe([("low", Boots, "Slim", false), ("high", Dress, "Curvy", true)]);
        plan.Builds[1].Preset.Sliders.ShouldBe(new Dictionary<string, SliderValue> { ["Waist"] = new(40, 70), ["Arms"] = new(5, 6) }, ignoreOrder: true);
        plan.Builds[1].Zaps.ShouldBe(new Dictionary<string, bool> { ["Belt"] = true });
        plan.Builds[0].Zaps.ShouldBeEmpty();
    }

    [Fact]
    public void WithoutAPresetACustomOutfitHasItsOwnShapeAndWhatIsWrongIsTold()
    {
        Plan(Custom("l", (Dress, new()))).Builds.ShouldHaveSingleItem().Preset.ShouldBe(Preset.None);

        var gone = new OutfitId("a.osp", "Hat");
        var plan = Plan(Custom("l", (Dress, new() { Preset = new("Gone.xml", "Gone") }), (Boots, new() { Preset = new("Gone.xml", "Gone") }), (gone, new())));
        plan.Builds.ShouldBeEmpty();
        plan.Problems.ShouldBe([new PresetGone("l", new("Gone.xml", "Gone")), new OutfitGone("l", gone)]);
        Plan(Custom("l", (Dress, new()), (DressMen, new()))).Problems.ShouldHaveSingleItem().ShouldBeOfType<OutfitsTied>();
    }

    [Fact]
    public void AnOutfitGoesIntoACustomLayerAsTheTopmostLayerWithItHasIt()
    {
        var set = new OutfitSettings { Preset = new("Slim.xml", "Slim"), Zaps = new Dictionary<string, bool> { ["Belt"] = true } };
        RulesLayer[] layers = [Layer("low", "Slim", ["All"], []), Layer("mid", "Curvy", ["Women"], [], morphs: true), Custom("other", (Dress, set)), Custom("off", (Boots, set)), Custom("new", (DressMen, set))];
        var project = new Project("P", null, [.. layers], [.. layers.Select(l => new LayerItem(l.Id) { Enabled = l.Id != "off" })]);

        var custom = ((OutfitChoices)CustomOutfits.Add(project, _mods.Read(), "new", [Dress, Boots, DressMen, new("a.osp", "Hat")]).Layers.Single(l => l.Id == "new").Settings!).Custom!;

        custom[Dress].ShouldBe(set);
        custom[Boots].ShouldBe(new OutfitSettings { Preset = new("Curvy.xml", "Curvy"), Morphs = true });
        custom[DressMen].ShouldBe(set);
        custom[new("a.osp", "Hat")].ShouldBe(new OutfitSettings());
        CustomOutfits.Add(project, _mods.Read(), "low", [Dress]).ShouldBeSameAs(project);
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
        Settings = new OutfitChoices { Groups = groups.ToHashSet(), Outfits = outfits.ToHashSet(), Preset = preset is null ? null : new PresetId($"{preset}.xml", preset), Morphs = morphs },
    };

    private static RulesLayer Custom(string id, params (OutfitId Outfit, OutfitSettings Settings)[] outfits) =>
        new(id, id, EspWriter.Id) { Settings = new OutfitChoices { Custom = outfits.ToDictionary(o => o.Outfit, o => o.Settings) } };

    private static string Zap(string name) => $"""<Slider name="{name}" zap="true"><Data target="S" local="true">shape.nif\{name}</Data></Slider>""";
}
