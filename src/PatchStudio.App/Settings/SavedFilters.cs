// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Settings;
using PatchStudio.ViewModels.Projects.Filters;
using ReactiveUI.Reactive;

namespace PatchStudio.Settings;

/// <summary>The record list filters the user saved by name, kept in <c>filters.xml</c> for every project; each change is written at once.</summary>
internal sealed class SavedFilters : ReactiveObject
{
    private static readonly XNamespace Namespace = "urn:patchstudio:filters";

    private static readonly XmlFormat Format = new(
        Namespace + "filters",
        XmlSchemas.FromResource(typeof(SavedFilters).Assembly, "PatchStudio.Settings.filters.xsd"));

    private readonly SettingsFile _file;

    private SavedFilters(SettingsFile file)
    {
        _file = file;
        All =
        [
            .. (file.Root?.Elements(Namespace + "filter") ?? []).Select(f => new SavedFilter(
                (string)f.Attribute("name")!,
                [
                    .. f.Elements(Namespace + "chip").Select(c => new SavedChip(
                        (string)c.Attribute("kind")!,
                        (bool)c.Attribute("negated")!,
                        [.. c.Elements(Namespace + "value").Select(v => new SavedValue((string)v.Attribute("key")!, (string)v.Attribute("name")!))])),
                ],
                (bool?)f.Attribute("group") ?? false,
                (bool?)f.Attribute("textures") ?? false)),
        ];
    }

    /// <summary>The saved filters, in the order saved.</summary>
    public IReadOnlyList<SavedFilter> All
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Its file, when that could not be read and so gave none of these; null otherwise.</summary>
    public UnreadSettings? Unread => _file.Unread;

    public static SavedFilters Load(string path) => new(SettingsFile.Load(path, Format));

    /// <summary>Keeps the filter, in place of one of the same name.</summary>
    public void Save(SavedFilter filter)
    {
        All = All.Any(f => f.Name == filter.Name) ? [.. All.Select(f => f.Name == filter.Name ? filter : f)] : [.. All, filter];
        Write();
    }

    public void Delete(string name)
    {
        All = [.. All.Where(f => f.Name != name)];
        Write();
    }

    private void Write() =>
        _file.Save(new XElement(
            Namespace + "filters",
            All.Select(f => new XElement(
                Namespace + "filter",
                new XAttribute("name", f.Name),
                f.Group ? new XAttribute("group", true) : null,
                f.Textures ? new XAttribute("textures", true) : null,
                f.Chips.Select(c => new XElement(
                    Namespace + "chip",
                    new XAttribute("kind", c.Kind),
                    new XAttribute("negated", c.Negated),
                    c.Values.Select(v => new XElement(Namespace + "value", new XAttribute("key", v.Key), new XAttribute("name", v.Name)))))))));
}
