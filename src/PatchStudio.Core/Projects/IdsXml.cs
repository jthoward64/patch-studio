// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class IdsXml
{
    public static XElement ToXml(IdRegistry ids) => new(
        Name("ids"),
        ids.Records.Count == 0
            ? null
            : new XElement(Name("records"), ids.Records.OrderBy(r => r.Key).Select(r => Place(
                new XElement(Name("record"), new XAttribute("local", Hex(r.Key)), ids.EditorIds.TryGetValue(r.Key, out var editorId) ? new XAttribute("editorId", editorId) : null), r.Value))),
        ids.Keywords.Count == 0
            ? null
            : new XElement(
                Name("keywords"),
                ids.Keywords.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase).Select(k => Place(new XElement(Name("keyword"), new XAttribute("editorId", k.Key)), k.Value))));

    /// <summary>The registry; an entry that does not read is skipped and the first of a repeat kept.</summary>
    public static IdRegistry FromXml(XElement root)
    {
        var records = new Dictionary<uint, PartId>();
        var editorIds = new Dictionary<uint, string>();
        foreach (var record in root.Element(Name("records"))?.Elements(Name("record")) ?? [])
        {
            if (Id((string?)record.Attribute("local")) is { } local && PlaceOf(record) is { } place && records.TryAdd(local, place)
                && (string?)record.Attribute("editorId") is { Length: > 0 } editorId)
            {
                editorIds[local] = editorId;
            }
        }
        var keywords = new Dictionary<string, PartId>(StringComparer.OrdinalIgnoreCase);
        foreach (var keyword in root.Element(Name("keywords"))?.Elements(Name("keyword")) ?? [])
        {
            if ((string?)keyword.Attribute("editorId") is { } editorId && PlaceOf(keyword) is { } place)
            {
                keywords.TryAdd(editorId, place);
            }
        }
        return new IdRegistry(records, keywords) { EditorIds = editorIds };
    }

    private static XElement Place(XElement element, PartId place)
    {
        element.Add(new XAttribute("part", place.Part), new XAttribute("id", Hex(place.Id)));
        return element;
    }

    private static PartId? PlaceOf(XElement element) =>
        (int?)element.Attribute("part") is { } part and >= 0 && Id((string?)element.Attribute("id")) is { } id ? new PartId(part, id) : null;

    private static string Hex(uint id) => id.ToString("X6", CultureInfo.InvariantCulture);

    private static uint? Id(string? text) => uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id) ? id : null;
}
