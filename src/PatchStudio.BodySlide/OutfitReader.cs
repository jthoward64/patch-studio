// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Reads the outfits of a slider set file.</summary>
/// <param name="exists">Whether the modlist has a file BodySlide can read, relative to the data folder.</param>
/// <param name="home">The folder BodySlide keeps its projects in, relative to the data folder.</param>
/// <param name="game">The game.</param>
/// <param name="groups">The names of the groups that list an outfit's name.</param>
internal sealed class OutfitReader(Func<string, bool> exists, string home, GameCategory game, Func<string, IEnumerable<string>> groups)
{
    /// <param name="file">The file's path under <c>SliderSets</c>.</param>
    /// <param name="root">What it holds.</param>
    /// <returns>Each project, with its outfit: null for one whose output would be written nowhere or outside the data folder.</returns>
    public IEnumerable<(LinkedProject Project, Outfit? Outfit)> Read(string file, XElement root)
    {
        var old = Old(root);
        return root.Elements()
            .Where(s => IsProject(s) && s.Attribute("name") is not null)
            // the last of a name is the one BodySlide keeps
            .GroupBy(s => new OutfitId(file, (string)s.Attribute("name")!))
            .Select(g => Read(g.Key, g.Last(), old));
    }

    private (LinkedProject Project, Outfit? Outfit) Read(OutfitId id, XElement set, bool old)
    {
        var folder = set.Element(old ? "SetFolder" : "DataFolder")?.Value ?? "";
        var folders = Folders(set.Elements(old ? "BaseShapeName" : "Shape"), folder);
        var sliders = Sliders(set, old).ToList();
        var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var missing = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var data in sliders.SelectMany(s => s.Elements(Data(old))))
        {
            if (folders.TryGetValue((string?)data.Attribute("target") ?? "", out var shared) && FileOf(data.Value) is { } name)
            {
                var candidates = (data.Flag("local") ? [folder] : shared).Select(f => In(f, name)).ToList();
                // the first that is there is the one read
                var there = candidates.FirstOrDefault(exists);
                (there is null ? missing : found).Add(there ?? candidates[0]);
            }
        }
        var mesh = set.Element("SourceFile")?.Value is { Length: > 0 } source && In(folder, source) is var path && exists(path) ? path : null;
        var project = LinkedProject.Of(id, set, folder, folders.Values.SelectMany(f => f)) with
        {
            Files = mesh is null ? [.. found] : [mesh, .. found],
            Definition = OutfitRecipes.Hash(old.ToString(System.Globalization.CultureInfo.InvariantCulture), set),
        };
        return (project, Outfit(project, set, sliders, mesh, [.. found], [.. missing]) is { } outfit ? outfit with { Body = BodyOf(id, set, old) } : null);
    }

    private BodyType? BodyOf(OutfitId id, XElement set, bool old) => BodyFamily.BodyOf(
        game,
        set.Elements("Slider").Select(s => (string?)s.Attribute("name")).OfType<string>().ToHashSet(StringComparer.Ordinal),
        [
            id.Name,
            Path.GetFileName(id.File),
            string.Join(' ', set.Elements(old ? "BaseShapeName" : "Shape").Select(s => $"{(string?)s.Attribute("target")} {s.Value}")),
            string.Join(' ', groups(id.Name)),
        ]);

    private static Outfit? Outfit(LinkedProject project, XElement set, IReadOnlyList<XElement> sliders, string? mesh, IReadOnlyList<string> found, IReadOnlyList<string> missing)
    {
        if (project.Output is not { } given || set.Element("OutputFile") is not { } outputFile)
        {
            return null;
        }
        // one spelling for the folders all outfits share, which are another each where case counts
        var file = Path.GetFileName(given);
        var output = string.Concat(given[..^file.Length].Select(char.ToLowerInvariant)) + file;
        var weights = outputFile.Flag("GenWeights", true);
        return new Outfit(project.Id, output, weights, !outputFile.Flag("PreventMorphFile"), [.. Zaps(sliders, weights)], mesh, found, missing) { Definition = project.Definition };
    }

    // as given when it leaves the data folder, where nothing is found
    private string In(string folder, string file)
    {
        var path = $"{home}/ShapeData/{folder}/{file}";
        return SliderXml.Within(path) ?? path;
    }

    // the folders data of other projects is looked for in, by the target shapes name
    private static Dictionary<string, string[]> Folders(IEnumerable<XElement> shapes, string folder)
    {
        var folders = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var shape in shapes.Where(s => s.Value.Length > 0))
        {
            var given = ((string?)shape.Attribute("DataFolder"))?.Split(';', StringSplitOptions.RemoveEmptyEntries) ?? [];
            folders.TryAdd((string?)shape.Attribute("target") ?? shape.Value, given.Length > 0 ? given : [folder]);
        }
        return folders;
    }

    // a .bsd is one slider's data, any other file holds many, the slider's own named after the last slash
    private static string? FileOf(string data)
    {
        if (data.Length <= 4)
        {
            return null;
        }
        if (data.EndsWith(".bsd", StringComparison.OrdinalIgnoreCase))
        {
            return data;
        }
        var split = data.LastIndexOfAny(['/', '\\']);
        return split > 0 ? data[..split] : null;
    }

    private static IEnumerable<Zap> Zaps(IEnumerable<XElement> sliders, bool weights) =>
        sliders.Where(s => s.Flag("zap") && !s.Flag("uv") && !s.Flag("hidden") && !s.Flag("clamp"))
            .DistinctBy(s => (string)s.Attribute("name")!, StringComparer.Ordinal)
            .Select(s => Zap.Of((string)s.Attribute("name")!, s.Number(weights ? "big" : "default"), s.Flag("invert")));

    /// <returns>The sliders of an outfit of the file, as it orders them; none when it does not have the outfit.</returns>
    public static IReadOnlyList<Slider> Sliders(XElement root, string outfit)
    {
        var old = Old(root);
        if (root.Elements().Where(IsProject).LastOrDefault(s => string.Equals((string?)s.Attribute("name"), outfit, StringComparison.OrdinalIgnoreCase)) is not { } set)
        {
            return [];
        }
        var weights = set.Element("OutputFile")?.Flag("GenWeights", true) ?? true;
        return
        [
            .. Sliders(set, old).Where(s => !s.Flag("hidden") && !s.Flag("clamp") && (!s.Flag("zap") || s.Flag("uv"))).DistinctBy(s => (string)s.Attribute("name")!, StringComparer.Ordinal)
                .Select(s => Slider(s, new(s.Number(weights ? "small" : "default"), s.Number(weights ? "big" : "default")))),
        ];
    }

    private static Slider Slider(XElement slider, SliderValue value)
    {
        var name = (string)slider.Attribute("name")!;
        if (!Toggles(slider))
        {
            return new(name, value);
        }
        var holds = new Dictionary<string, float>(StringComparer.Ordinal);
        foreach (var held in slider.Elements("Sets"))
        {
            if ((string?)held.Attribute("slider") is { Length: > 0 } other && other != name)
            {
                holds[other] = held.Number("value", 100);
            }
        }
        return new Toggle(name, value, holds);
    }

    private static bool Toggles(XElement slider) => slider.Flag("toggle") && !slider.Flag("zap");

    private static bool IsProject(XElement element) => element.Name.LocalName is "SliderSet" or LinkedProject.AddOnElement;

    private static bool Old(XElement root) => (int)root.Number("version") < 1;

    // a toggle needs no data, as it may only hold others
    private static IEnumerable<XElement> Sliders(XElement set, bool old) =>
        set.Elements("Slider").Where(s => s.Attribute("name") is not null && (s.Element(Data(old)) is not null || Toggles(s)));

    private static string Data(bool old) => old ? "datafile" : "Data";
}
