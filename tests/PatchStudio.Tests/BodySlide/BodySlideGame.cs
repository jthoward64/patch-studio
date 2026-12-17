// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.BodySlide;

internal static class BodySlideGame
{
    private const string Root = "CalienteTools/BodySlide";

    /// <summary>A dress in two mods that both write one file, and boots with a zap.</summary>
    public static SkyrimMo2 Make()
    {
        var game = new SkyrimMo2();
        static string Set(string name, string output, string slider = "") =>
            $"""<SliderSetInfo version="1"><SliderSet name="{name}"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>{output}</OutputFile><Shape target="S">S</Shape>{slider}</SliderSet></SliderSetInfo>""";
        game.Files("Earlier", $"{Root}/ShapeData/S/s.nif", "shape");
        game.Files("Earlier", $"{Root}/SliderSets/earlier.osp", Set("Dress", "dress"));
        game.Files("Earlier", $"{Root}/SliderSets/boots.osp", Set("Boots", "boots", """<Slider name="Laces" zap="true"><Data target="S" local="true">s.nif\Laces</Data></Slider>"""));
        game.Files("Later", $"{Root}/SliderSets/later.osp", Set("Dress", "dress"));
        game.Files("Earlier", $"{Root}/SliderPresets/p.xml", """<SliderPresets><Preset name="Slim"><SetSlider name="Waist" size="big" value="40"/></Preset></SliderPresets>""");
        game.Files("Earlier", $"{Root}/SliderGroups/g.xml", """<SliderGroups><Group name="All"><Member name="Dress"/><Member name="Boots"/></Group></SliderGroups>""");
        return game;
    }
}
