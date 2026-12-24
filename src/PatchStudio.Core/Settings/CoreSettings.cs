// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Settings;

/// <summary>The user's settings that change what PatchStudio builds, kept in <c>settings.xml</c>.</summary>
public sealed class CoreSettings
{
    private static readonly XNamespace Namespace = "urn:patchstudio:settings";

    private static readonly XmlFormat Format = new(
        Namespace + "settings",
        XmlSchemas.FromResource(typeof(CoreSettings).Assembly, "PatchStudio.Core.Settings.settings.xsd"));

    private readonly SettingsFile _file;

    private CoreSettings(SettingsFile file)
    {
        _file = file;
        var patchers = file.Root?.Element(Namespace + "patchers");
        DisabledPatchers = Ids(patchers, "disabled");
        QuietPatchers = Ids(patchers, "quiet");
        MeshShape = (bool?)file.Root?.Element(Namespace + "meshShape")?.Attribute("enabled") ?? false;
        OffersMissing = (bool?)file.Root?.Element(Namespace + "missing")?.Attribute("offered") ?? false;
        XLodGen = (string?)file.Root?.Element(Namespace + "xLodGen")?.Attribute("program");
        FasterNgio = (string?)file.Root?.Element(Namespace + "fasterNgio")?.Attribute("program");
        LipGenerator = (string?)file.Root?.Element(Namespace + "lipGenerator")?.Attribute("program");
        XVaSynth = (string?)file.Root?.Element(Namespace + "xVaSynth")?.Attribute("program");
        Programs =
        [
            .. (file.Root?.Element(Namespace + "programs")?.Elements(Namespace + "program") ?? [])
                .Select(p => new CustomProgram((string)p.Attribute("name")!, (string)p.Attribute("path")!, (string?)p.Attribute("arguments") ?? "", (bool?)p.Attribute("waitForDone") ?? false)),
        ];
        DynDolod = (string?)file.Root?.Element(Namespace + "dynDolod")?.Attribute("program");
        foreach (var config in file.Root?.Element(Namespace + "synthesis")?.Elements(Namespace + "config") ?? [])
        {
            if (Guid.TryParse((string?)config.Attribute("modlist"), out var modlist))
            {
                SynthesisConfigs[modlist] = (string)config.Attribute("path")!;
            }
        }
    }

    public static string DefaultPath { get; } =
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "settings.xml");

    /// <summary>The file it was loaded from, which <see cref="Save"/> writes.</summary>
    public string Path => _file.Path;

    /// <summary>The IDs of the installed patchers the user turned off.</summary>
    public HashSet<string> DisabledPatchers { get; }

    /// <summary>The IDs of the installed patchers whose suggestions the user turned off.</summary>
    public HashSet<string> QuietPatchers { get; }

    /// <summary>Whether patchers may measure what armor covers from its meshes; off until turned on.</summary>
    public bool MeshShape { get; set; }

    /// <summary>Whether patchers offer Traits for mods the load order lacks, where they can; off until turned on.</summary>
    public bool OffersMissing { get; set; }

    /// <summary>The DynDOLOD the user chose; null for one a mod manager installed.</summary>
    public string? DynDolod { get; set; }

    /// <summary>The xLODGen the user chose; null for one a mod manager installed.</summary>
    public string? XLodGen { get; set; }

    /// <summary>The FasterNGIO the user chose; null for one a mod manager installed.</summary>
    public string? FasterNgio { get; set; }

    /// <summary>The LipGenerator the user chose; null for one found with the game.</summary>
    public string? LipGenerator { get; set; }

    /// <summary>The xVASynth the user chose; null for none.</summary>
    public string? XVaSynth { get; set; }

    /// <summary>The programs the user added to run into layers, each name once.</summary>
    public IReadOnlyList<CustomProgram> Programs { get; set; }

    /// <summary>The Synthesis settings file the user picked for each modlist whose mod manager runs no Synthesis found.</summary>
    public Dictionary<Guid, string> SynthesisConfigs { get; } = [];

    /// <summary>Its file, when that could not be read and so gave none of these; null otherwise.</summary>
    public UnreadSettings? Unread => _file.Unread;

    public static CoreSettings Load(string path) => new(SettingsFile.Load(path, Format));

    public void Save() =>
        _file.Save(new XElement(
            Namespace + "settings",
            new XElement(Namespace + "patchers", Elements(DisabledPatchers, "disabled"), Elements(QuietPatchers, "quiet")),
            MeshShape ? new XElement(Namespace + "meshShape", new XAttribute("enabled", true)) : null,
            OffersMissing ? new XElement(Namespace + "missing", new XAttribute("offered", true)) : null,
            DynDolod is { } detail ? new XElement(Namespace + "dynDolod", new XAttribute("program", detail)) : null,
            XLodGen is { } terrain ? new XElement(Namespace + "xLodGen", new XAttribute("program", terrain)) : null,
            FasterNgio is { } grass ? new XElement(Namespace + "fasterNgio", new XAttribute("program", grass)) : null,
            LipGenerator is { } lips ? new XElement(Namespace + "lipGenerator", new XAttribute("program", lips)) : null,
            XVaSynth is { } voices ? new XElement(Namespace + "xVaSynth", new XAttribute("program", voices)) : null,
            Programs.Count > 0
                ? new XElement(Namespace + "programs", Programs.Select(p =>
                    new XElement(Namespace + "program", new XAttribute("name", p.Name), new XAttribute("path", p.Path), new XAttribute("arguments", p.Arguments), new XAttribute("waitForDone", p.WaitForDone))))
                : null,
            SynthesisConfigs.Count > 0
                ? new XElement(Namespace + "synthesis", SynthesisConfigs.OrderBy(c => c.Key).Select(c =>
                    new XElement(Namespace + "config", new XAttribute("modlist", c.Key), new XAttribute("path", c.Value))))
                : null));

    /// <summary>The loaded patchers the user has not turned off.</summary>
    public IEnumerable<LoadedPatcher> EnabledPatchers(PatcherLoadResult loaded) => loaded.Loaded.Where(p => !DisabledPatchers.Contains(p.Patcher.Manifest.Id));

    /// <summary>How to open a project as the settings stand now.</summary>
    public SessionOptions SessionOptions() => new(MeshShape, new HashSet<string>(QuietPatchers, StringComparer.Ordinal), OffersMissing, CacheFolder.Root);

    private static HashSet<string> Ids(XElement? patchers, string name) =>
        [with(StringComparer.Ordinal), .. (patchers?.Elements(Namespace + name) ?? []).Select(e => (string?)e.Attribute("id")).OfType<string>()];

    private static IEnumerable<XElement> Elements(HashSet<string> ids, string name) =>
        ids.Order(StringComparer.Ordinal).Select(id => new XElement(Namespace + name, new XAttribute("id", id)));
}
