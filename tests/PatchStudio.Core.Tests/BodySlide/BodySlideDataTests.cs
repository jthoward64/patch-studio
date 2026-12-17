// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>BodySlide's projects read from a modlist as BodySlide reads them.</summary>
public sealed class BodySlideDataTests : IDisposable
{
    private const string Tool = BodySlideMods.Tool;
    private readonly BodySlideMods _mods = new();

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void AnOutfitsSlidersAreThoseTheUserCanMoveWithWhereTheyAre()
    {
        const string data = """<Data target="S" local="true">s.nif\A</Data>""";
        _mods.Sets("Mod", "a.osp", BodySlideMods.Set("Dress", "dress", $"""
            <Slider name="Waist" small="10" big="30">{data}</Slider><Slider name="Arms">{data}</Slider><Slider name="Waist" big="9">{data}</Slider><Slider name="No data"/>
            <Slider name="Hidden" hidden="true">{data}</Slider><Slider name="Clamp" clamp="true">{data}</Slider><Slider name="Zap" zap="true" invert="true" big="100">{data}</Slider>
            """) + BodySlideMods.Set("One", "one", $"""<Slider name="Waist" small="10" big="30" default="5">{data}</Slider>""").Replace("<OutputFile>", """<OutputFile GenWeights="false">""", StringComparison.Ordinal));
        var game = _mods.Load();

        BodySlideData.SlidersOf(game, new("a.osp", "Dress")).ShouldBe([new("Waist", new(10, 30)), new("Arms", new(0, 0))]);
        BodySlideData.SlidersOf(game, new("a.osp", "One")).ShouldBe([new("Waist", new(5, 5))]);
        BodySlideData.SlidersOf(game, new("a.osp", "Gone")).ShouldBeEmpty();
        var zap = BodySlideData.Read(game).Find(new OutfitId("a.osp", "Dress"))!.Zaps.Single();
        (zap.On, zap.IsOn(Shape(100)), zap.IsOn(Shape(20))).ShouldBe((false, false, true));
        static Preset Shape(float value) => Preset.None with { Sliders = new Dictionary<string, SliderValue> { ["Zap"] = new(null, value) } };
    }

    [Fact]
    public void AnOutfitHasTheFilesItBuildsTheZapsTheUserCanSetAndItsSources()
    {
        Shape("Mod", "Boots/boots.nif", "Boots/boots.osd");
        Sets("Mod", "boots.osp", """
            <SliderSet name="Boots">
              <DataFolder>Boots</DataFolder><SourceFile>boots.nif</SourceFile>
              <OutputPath>meshes\armor\\boots</OutputPath><OutputFile>boots</OutputFile>
              <Shape target="Boots">Boots</Shape>
              <Slider name="Waist" small="0" big="100"><Data name="w" target="Boots" local="true">boots.osd\w</Data></Slider>
              <Slider name="Laces" zap="true" big="100"><Data name="l" target="Boots" local="true">boots.osd\l</Data></Slider>
              <Slider name="Socks" zap="true" big="0"><Data name="s" target="Boots" local="true">boots.osd\s</Data></Slider>
              <Slider name="Inside" zap="true" hidden="true" big="0"><Data name="i" target="Boots" local="true">boots.osd\i</Data></Slider>
              <Slider name="No data" zap="true" big="0"/>
            </SliderSet>
            """);

        var boots = Read("+Mod\n").Outfits.ShouldHaveSingleItem();

        boots.Id.ShouldBe(new OutfitId("BOOTS.osp", "boots"));
        boots.Output.ShouldBe("meshes/armor/boots/boots");
        boots.Files(morphs: true).ShouldBe(["meshes/armor/boots/boots_0.nif", "meshes/armor/boots/boots_1.nif", "meshes/armor/boots/boots.tri"]);
        boots.Files(morphs: false).Count().ShouldBe(2);
        boots.Zaps.ShouldBe([new Zap("Laces", true), new Zap("Socks", false)]);
        boots.Mesh.ShouldBe($"{Tool}/ShapeData/Boots/boots.nif");
        boots.Data.ShouldBe([$"{Tool}/ShapeData/Boots/boots.osd"]);
        boots.Missing.ShouldBeEmpty();
    }

    [Fact]
    public void AnOutfitWithoutWeightsOrMorphsBuildsOneMesh()
    {
        Sets("Mod", "a.osp", Set("One", "meshes/one", """GenWeights="false" PreventMorphFile="true" """));

        Read("+Mod\n").Outfits.ShouldHaveSingleItem().Files(morphs: true).ShouldBe(["meshes/one.nif"]);
    }

    [Fact]
    public void SliderDataIsLookedForInTheFoldersItsShapeNamesAndWhatIsNowhereIsMissing()
    {
        Shape("Mod", "Own/own.nif", "Body/body.osd", "Body/old.bsd");
        Sets("Mod", "a.osp", """
            <SliderSet name="A">
              <DataFolder>Own</DataFolder><SourceFile>own.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>a</OutputFile>
              <Shape target="Skin" DataFolder="Elsewhere;Body">Skin_1</Shape>
              <Slider name="1"><Data name="1" target="Skin">body.osd\1</Data></Slider>
              <Slider name="2"><Data name="2" target="Skin">old.bsd</Data></Slider>
              <Slider name="3"><Data name="3" target="Skin" local="true">body.osd\3</Data></Slider>
              <Slider name="4"><Data name="4" target="No such shape">nowhere.osd\4</Data></Slider>
            </SliderSet>
            """);

        var outfit = Read("+Mod\n").Outfits.ShouldHaveSingleItem();

        outfit.Data.ShouldBe([$"{Tool}/ShapeData/Body/body.osd", $"{Tool}/ShapeData/Body/old.bsd"]);
        outfit.Missing.ShouldBe([$"{Tool}/ShapeData/Own/body.osd"]);
    }

    [Fact]
    public void AMeshBesideItsDefinitionIsFoundAndOneThatIsNowhereIsNone()
    {
        File("Mod", "SliderSets/beside.nif", "x");
        Sets("Mod", "a.osp", """
            <SliderSet name="Beside"><DataFolder>..\SliderSets</DataFolder><SourceFile>beside.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>a</OutputFile></SliderSet>
            <SliderSet name="Gone"><DataFolder>Gone</DataFolder><SourceFile>gone.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>b</OutputFile></SliderSet>
            """);

        Read("+Mod\n").Outfits.Select(o => o.Mesh).ShouldBe([$"{Tool}/SliderSets/beside.nif", null]);
    }

    [Fact]
    public void TheFileThatWinsInTheModlistIsReadAndOutfitsOfOneNameInTwoFilesAreBothThere()
    {
        Sets("Low", "a.osp", Set("Dress", "meshes/low"));
        Sets("High", "a.osp", Set("Dress", "meshes/high"));
        Sets("Low", "men/b.osp", Set("Dress", "meshes/men"));

        Read("+High\n+Low\n").Outfits.Select(o => (o.Id.File, o.Output)).ShouldBe([("a.osp", "meshes/high"), ("men/b.osp", "meshes/men")]);
    }

    [Fact]
    public void AGroupHoldsTheMembersEveryFileGivesItThatAreThere()
    {
        Sets("Mod", "a.osp", Set("One", "meshes/1") + Set("Two", "meshes/2") + Set("Three", "meshes/3"));
        File("Mod", "SliderGroups/a.xml", """<SliderGroups><Group name="G"><Member name="One"/><Member name="Gone"/></Group></SliderGroups>""");
        File("Mod", "SliderGroups/sub/b.xml", """<SliderGroups><Group name="G"><Member name="Two"/><Member name="One"/></Group><Group name="H"/></SliderGroups>""");

        var data = Read("+Mod\n");

        data.Groups.ShouldBe(["G", "H"]);
        data.In("G").Select(o => o.Id.Name).Order().ShouldBe(["One", "Two"]);
        data.In("H").ShouldBeEmpty();
        data.In("None").ShouldBeEmpty();
    }

    [Fact]
    public void APresetHasItsValuesForBothEndsOfTheWeight()
    {
        File("Mod", "SliderPresets/p.xml", """
            <SliderPresets>
              <Preset name="Slim" set="Body"><Group name="3BA"/>
                <SetSlider name="Waist" size="small" value="20"/><SetSlider name="Waist" size="big" value="-35.5"/><SetSlider name="Arms" size="both" value="50"/>
              </Preset>
              <Preset name="Slim"/>
            </SliderPresets>
            """);

        var preset = Read("+Mod\n").Presets.ShouldHaveSingleItem();

        preset.Id.ShouldBe(new PresetId("P.xml", "Slim"));
        preset.Groups.ShouldBe(["3BA"]);
        preset.Sliders["Waist"].ShouldBe(new SliderValue(20, -35.5f));
        preset.Sliders["Arms"].ShouldBe(new SliderValue(50, 50));
    }

    [Fact]
    public void AFileOnlyBodySlidesParserTakesIsReadAndOneNobodyCanReadIsNamed()
    {
        File("Mod", "SliderSets/declared.osp", """<?xml version="1.0" encoding="UT\!3BAF-8"?><SliderSetInfo version="1">""" + Set("A", "meshes/a") + "</SliderSetInfo>");
        File("Mod", "SliderGroups/ampersand.xml", """<SliderGroups><Group name="Salt &amp; Pepper & Co &apos"><Member name="A"/></Group></SliderGroups>""");
        File("Mod", "SliderSets/cut.osp", """<SliderSetInfo version="1"><SliderSet""");

        var data = Read("+Mod\n");

        data.Outfits.ShouldHaveSingleItem().Id.Name.ShouldBe("A");
        data.In("Salt & Pepper & Co &apos").ShouldHaveSingleItem();
        data.Unreadable.ShouldBe([$"{Tool}/SliderSets/cut.osp"]);
    }

    [Fact]
    public void TheOldFormatIsRead()
    {
        Shape("Mod", "Old/old.nif", "Old/old.bsd");
        File("Mod", "SliderSets/old.xml", """
            <SliderSetInfo><SliderSet name="Old">
              <SetFolder>Old</SetFolder><SourceFile>old.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>old</OutputFile>
              <BaseShapeName target="S">S</BaseShapeName><Slider name="1"><datafile target="S">old.bsd</datafile></Slider>
            </SliderSet></SliderSetInfo>
            """);

        var old = Read("+Mod\n").Outfits.ShouldHaveSingleItem();

        (old.Mesh, old.Data.Single()).ShouldBe(($"{Tool}/ShapeData/Old/old.nif", $"{Tool}/ShapeData/Old/old.bsd"));
    }

    [Fact]
    public void AnOutfitThatWouldWriteOutsideTheDataFolderIsLeftOut()
    {
        Sets("Mod", "a.osp", Set("Out", @"meshes\..\..\x") + Set("Drive", @"C:\x") + Set("Nowhere", "", file: "") + Set("In", "meshes/in"));

        var data = Read("+Mod\n");

        data.Outfits.ShouldHaveSingleItem().Id.Name.ShouldBe("In");
        data.Unusable.Select(o => o.Name).ShouldBe(["Out", "Drive", "Nowhere"]);
    }

    [Fact]
    public void EachGameHasItsOwnFolder()
    {
        BodySlideData.FolderOf(GameRelease.SkyrimSE).ShouldBe(Tool);
        BodySlideData.FolderOf(GameRelease.Fallout4).ShouldBe("Tools/BodySlide");
    }

    private static string Set(string name, string output, string attributes = "", string? file = null)
    {
        var slash = output.LastIndexOfAny(['/', '\\']);
        return $"""<SliderSet name="{name}"><OutputPath>{output[..Math.Max(slash, 0)]}</OutputPath><OutputFile {attributes}>{file ?? output[(slash + 1)..]}</OutputFile></SliderSet>""";
    }

    private void Sets(string mod, string file, string sets) => _mods.Sets(mod, file, sets);

    private void Shape(string mod, params string[] files) => _mods.Shape(mod, files);

    private void File(string mod, string path, string content) => _mods.File(mod, path, content);

    private BodySlideData Read(string modList) => _mods.Read(modList);
}
