// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class LayerXml
{
    public static XElement ToXml(RulesLayer layer) => new(
        Name("layer"),
        new XAttribute("id", layer.Id),
        new XAttribute("name", layer.Name),
        new XAttribute("target", layer.Target),
        layer.Created.Count == 0
            ? null
            : new XElement(Name("created"), layer.Created.Select(c => new XElement(
                Name("createRecord"), new XAttribute("type", c.RecordType), new XAttribute("record", c.Record.ToString()), new XAttribute("editorId", c.EditorId)))),
        new XElement(Name("rules"), layer.Rules.Select(r => new XElement(Name("rule"), RuleXml.ToXml(r)))));

    /// <param name="element">The layer.</param>
    /// <param name="lenient">Whether a rule or created record that does not read is skipped, as in a file a newer version wrote; otherwise the layer does not read.</param>
    /// <returns>Null when the layer does not read.</returns>
    public static RulesLayer? FromXml(XElement element, bool lenient)
    {
        if (((string?)element.Attribute("id"), (string?)element.Attribute("name"), (string?)element.Attribute("target")) is not ({ } id, { } name, { } target))
        {
            return null;
        }
        var rules = element.Element(Name("rules"))?.Elements(Name("rule")).Select(RuleXml.FromXml).ToList() ?? [];
        var created = element.Element(Name("created"))?.Elements(Name("createRecord")).Select(Created).ToList() ?? [];
        return !lenient && (rules.Contains(null) || created.Contains(null))
            ? null
            : new RulesLayer(id, name, target, [.. rules.OfType<Contract.Rules.Rule>()], [.. created.OfType<CreateRecord>()]);
    }

    private static CreateRecord? Created(XElement e) =>
        (string?)e.Attribute("type") is { Length: > 0 } type && FormKey.TryFactory((string?)e.Attribute("record"), out var record) && (string?)e.Attribute("editorId") is { } editorId
            ? new CreateRecord(type, record, editorId)
            : null;
}
