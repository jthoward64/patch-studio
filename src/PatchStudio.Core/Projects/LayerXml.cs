// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class LayerXml
{
    public static XElement ToXml(RulesLayer layer) => new(
        Name("layer"),
        new XAttribute("id", layer.Id),
        new XAttribute("name", layer.Name),
        new XAttribute("target", layer.Target),
        new XElement(Name("actions"), layer.Actions.Select(ActionXml.ToXml)));

    /// <param name="element">The layer.</param>
    /// <param name="lenient">Whether an action that does not read is skipped, as in a file a newer version wrote; otherwise the layer does not read.</param>
    /// <returns>Null when the layer does not read.</returns>
    public static RulesLayer? FromXml(XElement element, bool lenient)
    {
        if (((string?)element.Attribute("id"), (string?)element.Attribute("name"), (string?)element.Attribute("target")) is not ({ } id, { } name, { } target))
        {
            return null;
        }
        var actions = element.Element(Name("actions"))?.Elements().Select(ActionXml.FromXml).ToList() ?? [];
        return !lenient && actions.Contains(null) ? null : new RulesLayer(id, name, target, [.. actions.OfType<ProjectAction>()]);
    }
}
