// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Settings;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Settings;

/// <summary>Where the user left off in each project, a file each in a folder of their own, named for the project file's path.</summary>
/// <param name="folder">The folder.</param>
internal sealed class LeftOffFiles(string folder)
{
    private static readonly XNamespace Namespace = "urn:patchstudio:leftoff";

    private static readonly XmlFormat Format = new(
        Namespace + "leftOff",
        XmlSchemas.FromResource(typeof(LeftOffFiles).Assembly, "PatchStudio.Settings.leftoff.xsd"));

    /// <returns>The file kept for the project.</returns>
    public string PathOf(string project) =>
        Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(project))))[..32] + ".xml");

    /// <returns>Where the user left off in the project; null when nothing readable is kept for it.</returns>
    public LeftOff? Load(string project) => SettingsFile.Load(PathOf(project), Format).Root is { } root ? Read(root) : null;

    public void Save(string project, LeftOff state)
    {
        var path = PathOf(project);
        SettingsFile.Load(path, Format).Save(Write(state));
    }

    private static LeftOff Read(XElement root)
    {
        var records = root.Element(Namespace + "records")!;
        var sort = records.Element(Namespace + "sort");
        return new LeftOff(
            new RecordsLeftOff(
                (string?)records.Attribute("kind"),
                new SavedFilter(
                    "",
                    [
                        .. records.Elements(Namespace + "chip").Select(c => new SavedChip(
                            (string)c.Attribute("kind")!,
                            (bool)c.Attribute("negated")!,
                            [.. c.Elements(Namespace + "value").Select(v => new SavedValue((string)v.Attribute("key")!, (string)v.Attribute("name")!))])),
                    ],
                    (bool)records.Attribute("group")!,
                    (bool)records.Attribute("textures")!),
                (string)records.Attribute("search")!,
                Keys(records.Elements(Namespace + "selected")),
                Key((string?)records.Attribute("focused")),
                Key((string?)records.Attribute("top")),
                sort is null ? null : new ColumnSort((string)sort.Attribute("column")!, (bool)sort.Attribute("descending")!)),
            Tab(root.Element(Namespace + "selection")!),
            [.. root.Elements(Namespace + "kept").Select(k => new KeptLeftOff((string)k.Attribute("kind")!, Keys(k.Elements(Namespace + "record")), Tab(k)))],
            (int?)root.Attribute("active"),
            (string?)root.Attribute("layer"));
    }

    private static TabLeftOff Tab(XElement tab) =>
        new(Enum.Parse<TraitsDocumentView>((string)tab.Attribute("view")!), (bool)tab.Attribute("men")!, (bool)tab.Attribute("sync")!);

    private static List<FormKey> Keys(IEnumerable<XElement> records) =>
        [.. records.Select(r => Key((string?)r.Attribute("key"))).OfType<FormKey>()];

    private static FormKey? Key(string? text) => FormKey.TryFactory(text, out var key) ? key : null;

    private static XElement Write(LeftOff state)
    {
        var records = state.Records;
        return new XElement(
            Namespace + "leftOff",
            state.Active is { } active ? new XAttribute("active", active) : null,
            state.Layer is { } layer ? new XAttribute("layer", layer) : null,
            new XElement(
                Namespace + "records",
                records.Kind is { } kind ? new XAttribute("kind", kind) : null,
                new XAttribute("search", records.Search),
                new XAttribute("group", records.Filter.Group),
                new XAttribute("textures", records.Filter.Textures),
                records.Focused is { } focused ? new XAttribute("focused", focused) : null,
                records.Top is { } top ? new XAttribute("top", top) : null,
                records.Sort is { } sort ? new XElement(Namespace + "sort", new XAttribute("column", sort.Column), new XAttribute("descending", sort.Descending)) : null,
                records.Filter.Chips.Select(c => new XElement(
                    Namespace + "chip",
                    new XAttribute("kind", c.Kind),
                    new XAttribute("negated", c.Negated),
                    c.Values.Select(v => new XElement(Namespace + "value", new XAttribute("key", v.Key), new XAttribute("name", v.Name))))),
                records.Selected.Select(r => new XElement(Namespace + "selected", new XAttribute("key", r)))),
            Tab("selection", state.Selection),
            state.Kept.Select(k =>
            {
                var tab = Tab("kept", k.Tab);
                tab.Add(new XAttribute("kind", k.Kind), k.Records.Select(r => new XElement(Namespace + "record", new XAttribute("key", r))));
                return tab;
            }));
    }

    private static XElement Tab(string name, TabLeftOff tab) =>
        new(Namespace + name, new XAttribute("view", tab.View), new XAttribute("men", tab.ForMen), new XAttribute("sync", tab.Sync));
}
