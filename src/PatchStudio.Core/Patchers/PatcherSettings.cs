// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Core.Patchers;

/// <summary>Which installed patchers the user turned off, by patcher ID.</summary>
public sealed class PatcherSettings
{
    private const int Version = 1;

    private PatcherSettings(string path, IEnumerable<string> disabled) => (Path, Disabled) = (path, [with(StringComparer.Ordinal), .. disabled]);

    public static string DefaultPath { get; } =
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "patchers.xml");

    /// <summary>The file it was loaded from, which <see cref="Save"/> writes.</summary>
    public string Path { get; }

    public HashSet<string> Disabled { get; }

    /// <returns>Every patcher on when the file is missing or unreadable.</returns>
    public static PatcherSettings Load(string path)
    {
        try
        {
            var root = XDocument.Load(path).Root;
            return new PatcherSettings(path, (int?)root?.Attribute("version") == Version
                ? root.Elements("disabled").Select(e => (string?)e.Attribute("id")).OfType<string>()
                : []);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return new PatcherSettings(path, []);
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        new XDocument(new XElement(
            "patchers",
            new XAttribute("version", Version),
            Disabled.Order(StringComparer.Ordinal).Select(id => new XElement("disabled", new XAttribute("id", id))))).Save(Path);
    }

    /// <summary>The loaded patchers the user has not turned off.</summary>
    public IEnumerable<LoadedPatcher> Enabled(PatcherLoadResult loaded) => loaded.Loaded.Where(p => !Disabled.Contains(p.Patcher.Manifest.Id));
}
