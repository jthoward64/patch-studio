// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Xml.Linq;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Inpc.Controls;
using PatchStudio.Core.Assets;
using PatchStudio.ViewModels.Models;
using PatchStudio.Views.Projects.Panels;

namespace PatchStudio.Views.Projects;

/// <summary>Panel layouts as files: the tree of docks, splits and tabs.</summary>
/// <remarks>
/// Dock's objects are rebuilt through the factory rather than deserialized: their commands are made by their
/// constructors, which deserializing skips. Floating windows are not kept.
/// </remarks>
internal static class LayoutStore
{
    private const int Version = 0;

    /// <summary>A layout, rebuilt; null when there is none or it cannot be read.</summary>
    /// <remarks>
    /// A closed panel stays closed and a pinned one pinned. A panel the layout lacks, such as one added since it was saved,
    /// goes where it goes by default; a layout without Traits, which has no dock to join, is dropped.
    /// </remarks>
    /// <param name="factory">Builds the docks and panels.</param>
    /// <param name="path">The layout in use, or a saved one.</param>
    public static IRootDock? Load(ProjectDockFactory factory, string path) => Safely(() =>
    {
        var root = XDocument.Load(path).Root;
        if (root is null || (int?)root.Attribute("version") != Version || root.Elements().SingleOrDefault(e => e.Name != "closed" && e.Name != "pinned") is not { } main
            || Build(main, factory) is not { } dock)
        {
            return null;
        }
        var layout = factory.Root(dock);
        Close(layout, root.Elements("closed"), factory);
        Pin(layout, root.Elements("pinned"), factory);
        var panels = ProjectDockFactory.Dockables(layout).ToList();
        var missing = ProjectDockFactory.PanelIds.Where(id => panels.All(p => p.Id != id)).Select(ProjectDockFactory.Panel).ToList();
        return missing.All(p => p is ITool tool && factory.Home(layout, tool)) ? layout : null;
    });

    private static void Pin(IRootDock layout, IEnumerable<XElement> pinned, ProjectDockFactory factory)
    {
        foreach (var e in pinned)
        {
            if (ProjectDockFactory.Panel((string?)e.Attribute("panel") ?? "") is ITool panel && Side(layout, (string?)e.Attribute("side"), factory) is { } side)
            {
                panel.Owner = layout;
                side.Add(panel);
            }
        }
    }

    private static IList<IDockable>? Side(IRootDock layout, string? side, ProjectDockFactory factory) => side switch
    {
        "left" => layout.LeftPinnedDockables ??= factory.CreateList<IDockable>(),
        "right" => layout.RightPinnedDockables ??= factory.CreateList<IDockable>(),
        "top" => layout.TopPinnedDockables ??= factory.CreateList<IDockable>(),
        "bottom" => layout.BottomPinnedDockables ??= factory.CreateList<IDockable>(),
        _ => null,
    };

    // closed tools wait in the root, each remembering the dock it was closed from
    private static void Close(IRootDock layout, IEnumerable<XElement> closed, ProjectDockFactory factory)
    {
        var docks = ProjectDockFactory.Dockables(layout).OfType<IDock>().ToList();
        foreach (var e in closed)
        {
            if (ProjectDockFactory.Panel((string?)e.Attribute("panel") ?? "") is ITool panel)
            {
                panel.OriginalOwner = docks.FirstOrDefault(d => d.Id == (string?)e.Attribute("dock"));
                panel.Owner = layout;
                (layout.HiddenDockables ??= factory.CreateList<IDockable>()).Add(panel);
            }
        }
    }

    /// <returns>Whether the layout was saved.</returns>
    public static bool Save(IRootDock layout, string path) => Safely(() => Write(layout, path));

    /// <summary>Saves the layout, or throws why it cannot be written.</summary>
    /// <returns>False for a layout with nothing in it, which is not written.</returns>
    public static bool Write(IRootDock layout, string path)
    {
        if (layout.VisibleDockables is not [var main])
        {
            return false;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var closed = (layout.HiddenDockables ?? []).Select(p =>
            new XElement("closed", new XAttribute("panel", p.Id), p.OriginalOwner is { } dock ? new XAttribute("dock", dock.Id) : null));
        var pinned = new[] { ("left", layout.LeftPinnedDockables), ("right", layout.RightPinnedDockables), ("top", layout.TopPinnedDockables), ("bottom", layout.BottomPinnedDockables) }
            .SelectMany(s => (s.Item2 ?? []).Select(p => new XElement("pinned", new XAttribute("side", s.Item1), new XAttribute("panel", p.Id))));
        new XDocument(new XElement("layout", new XAttribute("version", Version), Describe(main), closed, pinned)).Save(path);
        return true;
    }

    private static XElement Describe(IDockable dockable) => dockable switch
    {
        IProportionalDockSplitter => new XElement("splitter"),
        IProportionalDock dock => Dock("split", dock, new XAttribute("orientation", dock.Orientation)),
        IToolDock dock => Dock("tools", dock),
        IDocumentDock dock => Dock("documents", dock),
        RecordsPanel records =>
            new XElement("panel", new XAttribute("id", dockable.Id), new XAttribute("hidden", string.Join(' ', records.HiddenColumns.Order(StringComparer.Ordinal)))),
        Mesh3DPanel { Context: Mesh3DViewModel mesh } => new XElement(
            "panel",
            new XAttribute("id", dockable.Id),
            mesh.Kept is { } choice ? new XAttribute("part", choice.Part) : null,
            mesh.Kept?.Sex is { } sex ? new XAttribute("sex", sex) : null,
            mesh.Kept?.Race is { } race ? new XAttribute("race", race) : null,
            new XAttribute("link", mesh.LinkCamera)),
        TexturePanel { Context: TextureViewerViewModel { Kind: { } kind } } => new XElement("panel", new XAttribute("id", dockable.Id), new XAttribute("kind", kind)),
        _ => new XElement("panel", new XAttribute("id", dockable.Id)),
    };

    private static XElement Dock(string name, IDock dock, params XAttribute[] more) =>
        new(
            name,
            new XAttribute("id", dock.Id),
            new XAttribute("proportion", dock.Proportion.ToString(CultureInfo.InvariantCulture)),
            dock.ActiveDockable is { } active and not KeptTraitsPanel ? new XAttribute("active", active.Id) : null,
            more,
            (dock.VisibleDockables ?? []).Where(d => d is not KeptTraitsPanel).Select(Describe));

    private static IDockable? Build(XElement e, ProjectDockFactory factory)
    {
        if (e.Name.LocalName == "panel")
        {
            var panel = ProjectDockFactory.Panel((string?)e.Attribute("id") ?? "");
            switch (panel)
            {
                case RecordsPanel records when (string?)e.Attribute("hidden") is { } hidden:
                    records.HiddenColumns = hidden.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
                    break;
                case Mesh3DPanel mesh:
                    mesh.LinkCamera = (bool?)e.Attribute("link");
                    if (Enum.TryParse<ModelPart>((string?)e.Attribute("part"), out var part))
                    {
                        mesh.Choice = new MeshChoice(
                            part, Enum.TryParse<Mutagen.Bethesda.Plugins.Records.MaleFemaleGender>((string?)e.Attribute("sex"), out var sex) ? sex : null, (string?)e.Attribute("race"));
                    }
                    break;
                case TexturePanel texture:
                    texture.Kind = (string?)e.Attribute("kind");
                    break;
                default:
                    break;
            }
            return panel;
        }
        if (e.Name.LocalName == "splitter")
        {
            return new ProportionalDockSplitter();
        }
        IDock? dock = e.Name.LocalName switch
        {
            "split" => new ProportionalDock { Orientation = Enum.TryParse<Orientation>((string?)e.Attribute("orientation"), out var o) ? o : Orientation.Horizontal },
            "tools" => new ToolDock(),
            "documents" => factory.Documents(),
            _ => null,
        };
        if (dock is null)
        {
            return null;
        }
        dock.Id = (string?)e.Attribute("id") ?? "";
        dock.Proportion = double.TryParse((string?)e.Attribute("proportion"), NumberStyles.Float, CultureInfo.InvariantCulture, out var p) ? p : double.NaN;
        var children = e.Elements().Select(c => Build(c, factory)).ToList();
        if (children.Any(c => c is null))
        {
            return null;
        }
        dock.VisibleDockables = factory.CreateList([.. children.OfType<IDockable>()]);
        dock.ActiveDockable = children.OfType<IDockable>().FirstOrDefault(c => c.Id == (string?)e.Attribute("active")) ?? children.OfType<IDockable>().FirstOrDefault();
        return dock;
    }

    // a layout is a convenience: failing to read or write one must never stop the app
    [SuppressMessage("Design", "CA1031", Justification = "Any failure to read or write a layout falls back to the default one")]
    private static T? Safely<T>(Func<T> act)
    {
        try
        {
            return act();
        }
        catch (Exception)
        {
            return default;
        }
    }
}
