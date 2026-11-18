// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Patchers;

namespace PatchStudio.Core.Settings;

/// <summary>The user's settings that change what PatchStudio builds, kept in <c>settings.xml</c>.</summary>
public sealed class CoreSettings
{
    private static readonly XNamespace Namespace = "urn:patchstudio:settings";

    private static readonly XmlFormat Format = new(
        Namespace + "settings",
        XmlSchemas.FromResource(typeof(CoreSettings).Assembly, "PatchStudio.Core.Settings.settings.xsd"),
        []);

    private readonly SettingsFile _file;

    private CoreSettings(SettingsFile file)
    {
        _file = file;
        DisabledPatchers = [with(StringComparer.Ordinal), .. (file.Root?.Element(Namespace + "patchers")?.Elements(Namespace + "disabled") ?? [])
            .Select(e => (string?)e.Attribute("id")).OfType<string>()];
    }

    public static string DefaultPath { get; } =
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "settings.xml");

    /// <summary>The file it was loaded from, which <see cref="Save"/> writes.</summary>
    public string Path => _file.Path;

    /// <summary>The IDs of the installed patchers the user turned off.</summary>
    public HashSet<string> DisabledPatchers { get; }

    public static CoreSettings Load(string path) => new(SettingsFile.Load(path, Format));

    public void Save() =>
        _file.Save(new XElement(
            Namespace + "settings",
            new XElement(
                Namespace + "patchers",
                DisabledPatchers.Order(StringComparer.Ordinal).Select(id => new XElement(Namespace + "disabled", new XAttribute("id", id))))));

    /// <summary>The loaded patchers the user has not turned off.</summary>
    public IEnumerable<LoadedPatcher> EnabledPatchers(PatcherLoadResult loaded) => loaded.Loaded.Where(p => !DisabledPatchers.Contains(p.Patcher.Manifest.Id));
}
