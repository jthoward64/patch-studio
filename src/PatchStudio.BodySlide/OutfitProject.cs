// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using PatchStudio.Core.Modlists;
using PatchStudio.VirtualFolder;

namespace PatchStudio.BodySlide;

/// <summary>A BodySlide project of only the outfits of one run, each under a name of its own, so that nothing in the modlist stands in for another and BodySlide
/// has nothing to ask.</summary>
internal sealed class OutfitProject
{
    /// <summary>What its one group and its one preset are called.</summary>
    public const string Name = "Build";

    private OutfitProject(IReadOnlyDictionary<string, OutfitBuild> named, IReadOnlyList<(string Path, FolderFile File)> files) => (Named, Files) = (named, files);

    /// <summary>The outfits by the name they have in it; any missing here is no longer in its file.</summary>
    public IReadOnlyDictionary<string, OutfitBuild> Named { get; }

    /// <summary>Everything it needs, by path in the data folder.</summary>
    public IReadOnlyList<(string Path, FolderFile File)> Files { get; }

    /// <param name="data">The modlist's data.</param>
    /// <param name="root">The folder BodySlide keeps its projects in, relative to the data folder.</param>
    /// <param name="builds">The outfits, all of one preset.</param>
    /// <param name="folder">An empty folder for the files it is made of.</param>
    /// <param name="app">The folder BodySlide keeps its own files in.</param>
    public static OutfitProject Write(GameData data, string root, IReadOnlyList<OutfitBuild> builds, string folder, string app)
    {
        var files = new Dictionary<string, FolderFile>(StringComparer.OrdinalIgnoreCase);
        var named = new Dictionary<string, OutfitBuild>(StringComparer.Ordinal);
        void Add(string path, XElement content)
        {
            var real = Path.Combine(folder, Path.GetFileName(path));
            new XDocument(content).Save(real);
            files[$"{root}/{path}"] = new FolderFile(real);
        }
        foreach (var source in builds.GroupBy(b => b.Outfit.Id.File, StringComparer.OrdinalIgnoreCase))
        {
            var sets = data.TryGet($"{root}/SliderSets/{source.Key}", out var file) ? SliderXml.Read(() => data.OpenRead(file), "SliderSetInfo") : null;
            foreach (var build in source)
            {
                if (OutfitReader.Find(sets, build.Outfit.Id.Name) is not { } set)
                {
                    continue;
                }
                var name = (named.Count + 1).ToString("D5", CultureInfo.InvariantCulture);
                var own = new XElement(set);
                own.SetAttributeValue("name", name);
                var output = build.Outfit.Output;
                own.SetElementValue("OutputPath", Path.GetDirectoryName(output)!.Replace('/', '\\'));
                own.SetElementValue("OutputFile", Path.GetFileName(output));
                // one a file, as BodySlide reads an outfit's file again for each it builds
                Add($"SliderSets/{name}.osp", new XElement(sets!.Name, sets.Attributes(), own));
                named[name] = build;
            }
        }
        Add($"SliderGroups/{Name}-group.xml", new XElement("SliderGroups", new XElement("Group", new XAttribute("name", Name), named.Keys.Select(n => new XElement("Member", new XAttribute("name", n))))));
        Add($"SliderPresets/{Name}-preset.xml", new XElement("SliderPresets", PresetReader.Write(Name, builds[0].Preset)));
        new XDocument(new XElement("BuildSelection", named.SelectMany(n => n.Value.Zaps.Select(z => new XElement(
            "ZapChoice", new XAttribute("project", n.Key), new XAttribute("zap", z.Key), new XAttribute("choice", z.Value)))))).Save(Path.Combine(app, "BuildSelection.xml"));
        foreach (var path in named.Values.SelectMany(b => b.Outfit.Data.Prepend(b.Outfit.Mesh!)))
        {
            if (data.LoosePath(path) is { } real)
            {
                files[path] = new FolderFile(real);
            }
        }
        return new(named, [.. files.Select(f => (f.Key, f.Value))]);
    }
}
