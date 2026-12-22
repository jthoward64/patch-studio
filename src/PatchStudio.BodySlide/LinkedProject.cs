// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>A BodySlide project as others name it, and what a build of them reads of it.</summary>
/// <param name="Id">Which it is.</param>
/// <param name="Key">What tells it apart whatever its name; empty when it has nothing.</param>
/// <param name="AddOn">Whether it only adds sliders to its base projects.</param>
/// <param name="Bases">Its base projects, the one it is built from first.</param>
/// <param name="Needed">The add-ons its sliders are left out without.</param>
/// <param name="Folder">Its folder under <c>ShapeData</c>.</param>
internal sealed record LinkedProject(OutfitId Id, string Key, bool AddOn, IReadOnlyList<ProjectName> Bases, IReadOnlyList<ProjectName> Needed, string Folder)
{
    public const string AddOnElement = "SliderSetAddOn";

    /// <summary>The body it was made over, and the file it was in, relative to BodySlide's folder; null when it does not tell.</summary>
    public (string Name, string File)? Body { get; private init; }

    /// <summary>The folders its slider data is looked for in, under <c>ShapeData</c>.</summary>
    public IReadOnlyList<string> Folders { get; private init; } = [];

    /// <summary>Whether it has sliders that go on the body in outfits, but on nothing else of them.</summary>
    public bool BodyOnly { get; private init; }

    /// <summary>What it writes, relative to the data folder, without weight or extension; null when that is nowhere or outside it.</summary>
    public string? Output { get; private init; }

    /// <summary>The mesh it is made from, in its folder.</summary>
    public string Source { get; private init; } = "";

    /// <summary>Its mesh and slider data that are there, relative to the data folder.</summary>
    public IReadOnlyList<string> Files { get; init; } = [];

    /// <summary>Another once anything of it in its file changes.</summary>
    public string Definition { get; init; } = "";

    public static LinkedProject Of(OutfitId id, XElement set, string folder, IEnumerable<string> folders)
    {
        var sliders = set.Elements("Slider").ToList();
        return new(
            id, Text(set, "id"), set.Name.LocalName == AddOnElement,
            [.. set.Elements("BaseProject").Select(b => new ProjectName(Text(b, "ProjectName"), Text(b, "ProjectID")))],
            [.. sliders.Select(s => new ProjectName(Text(s, "addon"), Text(s, "addonid"))).Where(n => n != ProjectName.None).Distinct()],
            Plain(folder))
        {
            Body = set.Element("ReferenceInfo") is { } body && Text(body, "ProjectName") is { Length: > 0 } name ? (name, Text(body, "ProjectFile")) : null,
            Folders = [.. folders.Select(Plain).Distinct(StringComparer.OrdinalIgnoreCase)],
            Output = set.Element("OutputFile")?.Value is { } output && !string.IsNullOrWhiteSpace(output) ? SliderXml.Within($"{set.Element("OutputPath")?.Value}/{output}") : null,
            Source = Plain(set.Element("SourceFile")?.Value ?? ""),
            BodyOnly = sliders.Any(s => s.Flag("noautoconform")),
        };
    }

    private static string Text(XElement element, string attribute) => (string?)element.Attribute(attribute) ?? "";

    private static string Plain(string folder) => folder.Replace('\\', '/');
}

/// <summary>How a project names another: by either, in any case.</summary>
internal sealed record ProjectName(string Name, string Key)
{
    public static ProjectName None { get; } = new("", "");
}
