// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class DismissalsXml
{
    public static XElement ToXml(IReadOnlyDictionary<FormKey, IReadOnlySet<string>> dismissals) => new(
        Name("dismissals"),
        dismissals.OrderBy(d => d.Key.ToString(), StringComparer.Ordinal).SelectMany(d => d.Value.Order(StringComparer.Ordinal).Select(trait => new XElement(
            Name("dismissed"), new XAttribute("record", d.Key.ToString()), new XAttribute("trait", trait)))));

    /// <summary>The dismissals; one that does not read is skipped.</summary>
    public static IReadOnlyDictionary<FormKey, IReadOnlySet<string>> FromXml(XElement root)
    {
        var dismissals = new Dictionary<FormKey, HashSet<string>>();
        foreach (var dismissed in root.Elements(Name("dismissed")))
        {
            if (FormKey.TryFactory((string?)dismissed.Attribute("record"), out var record) && (string?)dismissed.Attribute("trait") is { Length: > 0 } trait)
            {
                if (!dismissals.TryGetValue(record, out var traits))
                {
                    dismissals[record] = traits = [with(StringComparer.Ordinal)];
                }
                traits.Add(trait);
            }
        }
        return dismissals.ToDictionary(d => d.Key, d => (IReadOnlySet<string>)d.Value);
    }
}
