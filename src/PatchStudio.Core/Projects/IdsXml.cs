// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class IdsXml
{
    public static XElement ToXml(IReadOnlyDictionary<string, uint> keywordIds) => new(
        Name("ids"),
        keywordIds.Count == 0
            ? null
            : new XElement(
                Name("keywords"),
                keywordIds.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase).Select(k => new XElement(
                    Name("keyword"), new XAttribute("editorId", k.Key), new XAttribute("id", k.Value.ToString("X6", CultureInfo.InvariantCulture))))));

    /// <summary>The keyword IDs; one that does not read is skipped and the first of a repeat kept.</summary>
    public static IReadOnlyDictionary<string, uint> FromXml(XElement root)
    {
        var keywordIds = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        foreach (var keyword in root.Element(Name("keywords"))?.Elements(Name("keyword")) ?? [])
        {
            if ((string?)keyword.Attribute("editorId") is { } editorId
                && uint.TryParse((string?)keyword.Attribute("id"), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id))
            {
                keywordIds.TryAdd(editorId, id);
            }
        }
        return keywordIds;
    }
}
