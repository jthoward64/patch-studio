// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using NiflySharp;
using PatchStudio.BodySlide;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>A Skyrim modlist whose mods have BodySlide projects.</summary>
internal sealed class BodySlideMods : IDisposable
{
    public const string Tool = "CalienteTools/BodySlide";

    /// <summary>A real mesh.</summary>
    public static byte[] Boots { get; } = System.IO.File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", "skyrimse", "outfits", "executioner", "boots_1.nif"));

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

    /// <summary>The shape of <see cref="Boots"/>.</summary>
    public static string ShapeName { get; } = ShapeOf(new MemoryStream(Boots)).Name.String;

    /// <summary>As <see cref="Set"/>, over the shape of <see cref="Boots"/>.</summary>
    public static string RealSet(string name, string output, string sliders) =>
        Set(name, output, sliders).Replace("<Shape target=\"S\">S</Shape>", $"<Shape target=\"S\">{ShapeName}</Shape>", StringComparison.Ordinal);

    /// <summary>As <see cref="RealSet"/>, an add-on to a project.</summary>
    public static string AddOn(string name, string output, string to, string sliders) =>
        RealSet(name, output, $"""<BaseProject ProjectName="{to}"/>{sliders}""").Replace("SliderSet", "SliderSetAddOn", StringComparison.Ordinal);

    public static string Slider(string name, string file, string attributes = "") =>
        $"""<Slider name="{name}" small="0" big="0" {attributes}><Data name="S{name}" target="S" local="true">{file}</Data></Slider>""";

    /// <param name="path">Under <c>ShapeData</c>.</param>
    /// <param name="content">What it holds.</param>
    /// <param name="mod">The mod's name.</param>
    public void Mesh(string path, byte[] content, string mod = "Mod") => Tree.File($"{TestAmethyst.Skyrim}/profiles/P/mods/{mod}/{Tool}/ShapeData/{path}", content);

    /// <summary>What a slider does, under <c>ShapeData</c>.</summary>
    public void Sliders(string path, IEnumerable<(int Vertex, Vector3 By)> moved, string mod = "Mod")
    {
        var all = moved.ToList();
        using var content = new MemoryStream();
        using var writer = new BinaryWriter(content);
        writer.Write(all.Count);
        foreach (var (vertex, by) in all)
        {
            writer.Write(vertex);
            writer.Write(by.X);
            writer.Write(by.Y);
            writer.Write(by.Z);
        }
        Mesh(path, content.ToArray(), mod);
    }

    public static List<Vector3> Vertices(Stream mesh) => [.. ShapeOf(mesh).VertexPositions];

    private static NiflySharp.Blocks.BSTriShape ShapeOf(Stream mesh)
    {
        using (mesh)
        {
            return new NifFile(mesh).GetShapes().OfType<NiflySharp.Blocks.BSTriShape>().First();
        }
    }

    public GameData Load(string modList = "+Mod\n") => GameData.Load(TestAmethyst.Profile(Tree, modList));

    public BodySlideData Read(string modList = "+Mod\n") => BodySlideData.Read(Load(modList));
}
