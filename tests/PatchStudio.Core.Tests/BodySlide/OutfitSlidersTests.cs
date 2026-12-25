// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Numerics;
using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>What the user can set of an outfit, with what it has from base projects and add-ons.</summary>
public sealed class OutfitSlidersTests : IDisposable
{
    private const string All = "+Extra\n+Base\n+Mod\n";
    private static readonly OutfitId Dress = new("a.osp", "Dress");

    private static readonly string Kinds =
        BodySlideMods.Slider("Größe", "Waist.bsd").Replace("small=\"0\" big=\"0\"", "small=\"10\" big=\"30\"", StringComparison.Ordinal)
        + BodySlideMods.Slider("Hidden", "Waist.bsd", "hidden=\"true\"") + BodySlideMods.Slider("Clamp", "Waist.bsd", "clamp=\"true\"") + BodySlideMods.Slider("Moved", "Waist.bsd", "uv=\"true\"")
        + BodySlideMods.Slider("Belt", "Waist.bsd", "zap=\"true\"") + BodySlideMods.Slider("Hood", "Waist.bsd", "zap=\"true\" invert=\"true\"") + BodySlideMods.Slider("Both", "Waist.bsd", "zap=\"true\" toggle=\"true\"")
        + BodySlideMods.Slider("Own", "Waist.bsd", "toggle=\"true\" togglevalue=\"50\"")
        + """<Slider name="Corset" toggle="true" small="0" big="100"><Sets slider="Größe" value="42.5"/><Sets slider="Belt"/><Sets slider="Corset" value="1"/></Slider><Slider name="No data"/>""";

    private readonly BodySlideMods _mods = new();

    public OutfitSlidersTests()
    {
        _mods.Mesh("Shape/shape.nif", BodySlideMods.Boots);
        _mods.Sliders("Shape/Waist.bsd", [(0, new Vector3(0, 0, 10))]);
    }

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void AToggleIsOneWithOrWithoutDataAndTellsWhatItHolds()
    {
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", Kinds));

        Told(Read("+Mod\n")).ShouldBe(["slider Größe 10 30", "slider Moved 0 0", "toggle Own 0 0", "toggle Corset 0 100 Größe=42.5 Belt=100", "zap Belt False False", "zap Hood True True", "zap Both False False"]);
    }

    [Fact]
    public void BodySlidesCodeAndTheProjectFileTellTheSame()
    {
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", Kinds));
        _mods.Sets("Extra", "extra.osp", BodySlideMods.AddOn("Extra", "dress", "Dress", ""));
        var data = _mods.Load(All);
        var outfit = BodySlideData.Read(data).Find(Dress)!;
        outfit.LinkedProjects.ShouldNotBeEmpty();

        Told(OutfitSliders.Read(data, outfit)).ShouldBe(Told(OutfitSliders.Own(data, outfit)));
    }

    [Fact]
    public void AnOutfitHasTheSlidersZapsAndTogglesOfItsBaseProjectAndAddOnsAndItsZapsAreBuilt()
    {
        var whole = Variant();

        Told(Read(All)).ShouldBe(["slider Hips 0 0", "slider Waist 0 0", "toggle Corset 0 0 Hips=80 Cuff=100", "zap Hem False False", "zap Cuff False False"], ignoreOrder: true);

        Vertices(new() { Zaps = new Dictionary<string, bool> { ["Hem"] = true, ["No such"] = true } }).ShouldBe(whole - 20);
        Vertices(new() { Sliders = new Dictionary<string, SliderValue> { ["Corset"] = new(100, 100) } }).ShouldBe(whole - 30);
    }

    [Fact]
    public void TheLastToggleThatIsOnHoldsASliderAtTheEndsItIsOnAt()
    {
        static Toggle Toggle(string name, float at) => new(name, new(0, 0), new Dictionary<string, float> { ["Waist"] = at });
        var sliders = new OutfitSliders([new Slider("Waist", new(1, 2)), Toggle("One", 30), Toggle("Two", 60)], []);
        HeldSlider? Held(SliderValue one, SliderValue two, string slider = "Waist") => sliders.Held(slider, t => t.Name == "One" ? one : two);

        Held(new(0, 0), new(0, 0)).ShouldBeNull();
        Held(new(100, 100), new(0, 0)).ShouldBe(new HeldSlider("One", new(30, 30)));
        Held(new(100, 100), new(100, 100)).ShouldBe(new HeldSlider("Two", new(60, 60)));
        Held(new(100, 0), new(0, 100)).ShouldBe(new HeldSlider("Two", new(30, 60)));
        Held(new(0, 100), new(0, 0)).ShouldBe(new HeldSlider("One", new(null, 30)));
        Held(new(100, 100), new(0, 0), "Hips").ShouldBeNull();
    }

    [Fact]
    public void AMissingBaseProjectIsToldAndTheOutfitBuiltAsItWasSaved()
    {
        Variant();
        Outfit(All).MissingBase.ShouldBeNull();
        var data = _mods.Load("+Mod\n");
        var outfit = BodySlideData.Read(data).Find(Dress)!;

        outfit.MissingBase.ShouldBe("Body");
        Told(OutfitSliders.Read(data, outfit)).ShouldBe(["slider Waist 0 0"]);
        var plan = BuildPlan.Of(BodySlideData.Read(data), [Layer(new())]);
        plan.Builds.ShouldHaveSingleItem();
        var gone = plan.Problems.ShouldHaveSingleItem().ShouldBeOfType<BaseGone>();
        (gone.Outfit.Id, gone.Stops).ShouldBe((Dress, false));

        // of the base project rather than the outfit
        _mods.Sets("Mod", "body.osp", BodySlideMods.RealSet("Body", "body", """<BaseProject ProjectID="key"/>"""));
        Outfit("+Mod\n").MissingBase.ShouldBe("key");
    }

    [Fact]
    public void AnAddOnIsAnOutfitOnceItMakesAFileOfItsOwnOrItsBaseProjectIsNotThere()
    {
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", BodySlideMods.Slider("Waist", "Waist.bsd")));
        _mods.Sets("Mod", "b.osp", BodySlideMods.AddOn("Part", "DRESS", "Dress", "") + BodySlideMods.AddOn("Alone", "alone", "Dress", BodySlideMods.Slider("Hem", "Waist.bsd"))
            + BodySlideMods.AddOn("Orphan", "dress", "Gone", ""));
        var data = _mods.Load();
        var read = BodySlideData.Read(data);

        read.Outfits.Select(o => o.Id.Name).ShouldBe(["Dress", "Alone", "Orphan"]);
        read.Unusable.ShouldBeEmpty();
        read.Outfits.Select(o => o.MissingBase).ShouldBe([null, null, "Gone"]);
        Told(OutfitSliders.Read(data, read.Outfits[1])).ShouldBe(["slider Waist 0 0", "slider Hem 0 0"], ignoreOrder: true);
        Told(OutfitSliders.Read(data, read.Outfits[0])).ShouldBe(["slider Waist 0 0"]);
    }

    [Fact]
    public void AHelperThatDoesNotStartOrFailsIsTold()
    {
        Variant();
        var data = _mods.Load(All);
        var outfit = BodySlideData.Read(data).Find(Dress)!;
        string Reason(string helper) => Should.Throw<ProblemException>(() => OutfitSliders.Read(data, outfit, helper)).Problem.ShouldBeOfType<Failed>().Message;
        string Script(string name, string does) => Sh.Runnable(_mods.Tree.File(name, $"#!/bin/sh\n{does}\n"));

        Reason(_mods.Tree.Path("gone")).ShouldNotBeEmpty();
        Reason(Script("broken", "echo no runtime >&2; exit 1")).ShouldBe("no runtime");
        Reason(Script("crash", "read -r asked; exit 139")).ShouldBe("BodySlide's code stopped on it");
        Reason(Script("fails", """read -r asked; echo '{"Problem":"for a reason","Sliders":[]}'""")).ShouldBe("for a reason");
    }

    // a dress over a body in another mod, for which a third has an add-on; gives how many vertices it has
    private int Variant()
    {
        _mods.Sliders("Shape/Hips.bsd", [(0, new Vector3(0, 0, 10))], "Base");
        _mods.Sliders("Shape/Cuff.bsd", Enumerable.Range(100, 30).Select(v => (v, Vector3.One)), "Base");
        _mods.Sliders("Shape/Hem.bsd", Enumerable.Range(200, 20).Select(v => (v, Vector3.One)), "Extra");
        _mods.Sets("Mod", "a.osp", BodySlideMods.RealSet("Dress", "dress", """<BaseProject ProjectName="Body"/>""" + BodySlideMods.Slider("Waist", "Waist.bsd")));
        _mods.Sets("Base", "body.osp", BodySlideMods.RealSet("Body", "body", BodySlideMods.Slider("Hips", "Hips.bsd") + BodySlideMods.Slider("Cuff", "Cuff.bsd", "zap=\"true\"")
            + """<Slider name="Corset" toggle="true"><Sets slider="Hips" value="80"/><Sets slider="Cuff"/></Slider>"""));
        _mods.Sets("Extra", "extra.osp", BodySlideMods.AddOn("Extra", "body", "Body", BodySlideMods.Slider("Hem", "Hem.bsd", "zap=\"true\"")));
        return BodySlideMods.Vertices(new MemoryStream(BodySlideMods.Boots)).Count;
    }

    private Outfit Outfit(string mods) => _mods.Read(mods).Find(Dress)!;

    private OutfitSliders Read(string mods)
    {
        var data = _mods.Load(mods);
        return OutfitSliders.Read(data, BodySlideData.Read(data).Find(Dress)!);
    }

    private int Vertices(OutfitSettings settings)
    {
        var data = _mods.Load(All);
        var build = BuildPlan.Of(BodySlideData.Read(data), [Layer(settings)]).Builds.ShouldHaveSingleItem();
        using var preview = new OutfitPreview(() => _mods.Tree.Dir("cache"));
        return BodySlideMods.Vertices(new MemoryStream(preview.Build(data, build)["meshes/dress_1.nif"])).Count;
    }

    private static RulesLayer Layer(OutfitSettings settings) => new("b", "b", EspWriter.Id) { Settings = new OutfitChoices { Custom = new Dictionary<OutfitId, OutfitSettings> { [Dress] = settings } } };

    private static List<string> Told(OutfitSliders sliders) =>
    [
        .. sliders.Sliders.Select(s => string.Create(CultureInfo.InvariantCulture, $"{(s is Toggle ? "toggle" : "slider")} {s.Name} {s.Value.Small} {s.Value.Big}")
            + (s is Toggle t ? string.Concat(t.Holds.Select(h => string.Create(CultureInfo.InvariantCulture, $" {h.Key}={h.Value}"))) : "")),
        .. sliders.Zaps.Select(z => $"zap {z.Name} {z.On} {z.Inverted}"),
    ];
}
