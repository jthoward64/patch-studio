// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class FieldPicksXml
{
    public static IEnumerable<XElement> ToXml(FieldPicks picks) =>
        [.. Of("on", picks.On), .. Of("off", picks.Off)];

    public static FieldPicks FromXml(XElement derived) => new(Read(derived, "on"), Read(derived, "off"));

    private static IEnumerable<XElement> Of(string name, IReadOnlySet<FieldPick> picks) =>
        picks.OrderBy(p => p.Record.ToString(), StringComparer.Ordinal).ThenBy(p => p.Field, StringComparer.Ordinal)
            .Select(p => new XElement(Name(name), new XAttribute("record", p.Record.ToString()), new XAttribute("field", p.Field)));

    private static HashSet<FieldPick> Read(XElement derived, string name) =>
    [
        .. derived.Elements(Name(name))
            .Select(e => FormKey.TryFactory((string?)e.Attribute("record"), out var record) && (string?)e.Attribute("field") is { Length: > 0 } field ? new FieldPick(record, field) : null)
            .OfType<FieldPick>(),
    ];
}
