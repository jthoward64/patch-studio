// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Presets;
using PatchStudio.Core.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.Settings;

/// <summary>The presets the user made, by name, kept in <c>presets.xml</c> for every project; each change is written at once.</summary>
internal sealed class UserPresets : ReactiveObject
{
    private static readonly XNamespace Namespace = "urn:patchstudio:presets";

    private static readonly XmlFormat Format = new(
        Namespace + "presets",
        XmlSchemas.FromResource(typeof(UserPresets).Assembly, "PatchStudio.Settings.presets.xsd"));

    private readonly SettingsFile _file;

    private UserPresets(SettingsFile file)
    {
        _file = file;
        All =
        [
            .. (file.Root?.Elements(Namespace + "preset") ?? []).Select(p => new Preset(
                (string)p.Attribute("name")!,
                p.Elements(Namespace + "set").ToDictionary(s => (string)s.Attribute("group")!, s => (string)s.Attribute("state")!, StringComparer.Ordinal))),
        ];
    }

    /// <summary>The user's presets in the order made, each named by its <see cref="Preset.Id"/>.</summary>
    public IReadOnlyList<Preset> All
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Its file, when that could not be read and so gave none of these; null otherwise.</summary>
    public UnreadSettings? Unread => _file.Unread;

    public static UserPresets Load(string path) => new(SettingsFile.Load(path, Format));

    /// <summary>Keeps the preset, in place of the one it was saved as before, or of one of the same name.</summary>
    /// <param name="preset">The preset as it is now.</param>
    /// <param name="was">The name it was kept under; null for a new one.</param>
    public void Save(Preset preset, string? was = null)
    {
        var replaced = was ?? preset.Id;
        var at = All.Select(p => p.Id).ToList().IndexOf(replaced);
        List<Preset> kept = [.. All.Where(p => p.Id != replaced && p.Id != preset.Id)];
        kept.Insert(at < 0 ? kept.Count : Math.Min(at, kept.Count), preset);
        All = kept;
        Write();
    }

    public void Delete(string name)
    {
        All = [.. All.Where(p => p.Id != name)];
        Write();
    }

    private void Write() =>
        _file.Save(new XElement(
            Namespace + "presets",
            All.Select(p => new XElement(
                Namespace + "preset",
                new XAttribute("name", p.Id),
                p.Settings.Select(s => new XElement(Namespace + "set", new XAttribute("group", s.Key), new XAttribute("state", s.Value)))))));
}
