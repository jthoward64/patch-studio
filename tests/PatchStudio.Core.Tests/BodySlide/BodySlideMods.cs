// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>A Skyrim modlist whose mods have BodySlide projects.</summary>
internal sealed class BodySlideMods : IDisposable
{
    public const string Tool = "CalienteTools/BodySlide";

    public TempTree Tree { get; } = new();

    public void Dispose() => Tree.Dispose();

    /// <param name="mod">The mod's name.</param>
    /// <param name="path">Under BodySlide's folder.</param>
    /// <param name="content">What it holds.</param>
    public void File(string mod, string path, string content) => Tree.File($"{TestAmethyst.Skyrim}/profiles/P/mods/{mod}/{Tool}/{path}", content);

    public void Sets(string mod, string file, string sets) => File(mod, $"SliderSets/{file}", $"""<SliderSetInfo version="1">{sets}</SliderSetInfo>""");

    public void Shape(string mod, params string[] files) => Array.ForEach(files, f => File(mod, $"ShapeData/{f}", "x"));

    public void Group(string mod, string name, params string[] members) =>
        File(mod, $"SliderGroups/{name}.xml", $"""<SliderGroups><Group name="{name}">{string.Concat(members.Select(m => $"""<Member name="{m}"/>"""))}</Group></SliderGroups>""");

    public void Preset(string mod, string name) => File(mod, $"SliderPresets/{name}.xml", $"""<SliderPresets><Preset name="{name}"/></SliderPresets>""");

    /// <summary>An outfit made from <c>ShapeData/Shape/shape.nif</c>.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="output">What it writes, in <c>meshes</c>.</param>
    /// <param name="sliders">Its sliders, over a shape named <c>S</c>.</param>
    public static string Set(string name, string output, string sliders = "") => $"""
        <SliderSet name="{name}">
          <DataFolder>Shape</DataFolder><SourceFile>shape.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>{output}</OutputFile><Shape target="S">S</Shape>{sliders}
        </SliderSet>
        """;

    public GameData Load(string modList = "+Mod\n") => GameData.Load(TestAmethyst.Profile(Tree, modList));

    public BodySlideData Read(string modList = "+Mod\n") => BodySlideData.Read(Load(modList));
}
