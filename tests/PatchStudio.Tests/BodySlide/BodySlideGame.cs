// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.BodySlide;

internal static class BodySlideGame
{
    private const string Root = "CalienteTools/BodySlide";

    /// <summary>A dress in two mods that both write one file, and boots with a zap; presets Slim for all of them and Wide for the boots.</summary>
    public static SkyrimMo2 Make()
    {
        var game = new SkyrimMo2();
        static string Set(string name, string output, string slider = "") =>
            $"""<SliderSetInfo version="1"><SliderSet name="{name}"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>{output}</OutputFile><Shape target="S">S</Shape>{slider}</SliderSet></SliderSetInfo>""";
        game.Files("Earlier", $"{Root}/ShapeData/S/s.nif", "shape");
        game.Files("Earlier", $"{Root}/SliderSets/earlier.osp", Set("Dress", "dress"));
        game.Files("Earlier", $"{Root}/SliderSets/boots.osp", Set("Boots", "boots", """<Slider name="Laces" zap="true"><Data target="S" local="true">s.nif\Laces</Data></Slider>"""));
        game.Files("Later", $"{Root}/SliderSets/later.osp", Set("Dress", "dress"));
        game.Files("Earlier", $"{Root}/SliderPresets/p.xml", """<SliderPresets><Preset name="Slim"><Group name="All"/><SetSlider name="Waist" size="big" value="40"/></Preset><Preset name="Wide"><Group name="Shoes"/></Preset></SliderPresets>""");
        game.Files("Earlier", $"{Root}/SliderGroups/g.xml", """<SliderGroups><Group name="All"><Member name="Dress"/><Member name="Boots"/></Group><Group name="Shoes"><Member name="Boots"/></Group></SliderGroups>""");
        return game;
    }

    /// <summary>As <see cref="Make"/>, the boots with a mesh that draws and sliders Waist, which moves its first vertices by up to 10, and Hips, which moves none.</summary>
    /// <param name="weights">Whether the boots have a mesh for each end of the weight slider, as Fallout 4's outfits do not.</param>
    public static SkyrimMo2 WithSliders(bool weights = true)
    {
        var game = Make();
        game.Files("Earlier", $"{Root}/SliderSets/boots.osp", $"""
            <SliderSetInfo version="1"><SliderSet name="Boots"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile GenWeights="{(weights ? "true" : "false")}">boots</OutputFile><Shape target="S">StormcloakFSLEEVES:0</Shape>
            <Slider name="Laces" zap="true"><Data name="SLaces" target="S" local="true">Laces.bsd</Data></Slider>
            <Slider name="Waist" {(weights ? "small=\"10\" big=\"20\"" : "default=\"20\"")}><Data name="SWaist" target="S" local="true">Waist.bsd</Data></Slider>
            <Slider name="Hips"><Data name="SHips" target="S" local="true">Hips.bsd</Data></Slider></SliderSet></SliderSetInfo>
            """);
        string Shape(string file) => game.Tree.Path($"MO2/mods/Earlier/{Root}/ShapeData/S/{file}");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "assets/skyrimse/outfits/guard/cuirassf_1.nif"), Shape("s.nif"), overwrite: true);
        Moves(Shape("Waist.bsd"), 30);
        Moves(Shape("Laces.bsd"), 30);
        Moves(Shape("Hips.bsd"), 0);
        return game;
    }

    // each of the first vertices up by 10
    private static void Moves(string path, int count)
    {
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write(count);
        for (var vertex = 0; vertex < count; vertex++)
        {
            writer.Write(vertex);
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(10f);
        }
    }
}
