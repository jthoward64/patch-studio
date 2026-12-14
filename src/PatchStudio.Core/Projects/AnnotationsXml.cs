// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class AnnotationsXml
{
    public static XElement ToXml(IReadOnlyDictionary<FormKey, FlagKind> flags) => new(
        Name("annotations"),
        flags.Where(f => f.Value != FlagKind.None).OrderBy(f => f.Key.ToString(), StringComparer.Ordinal)
            .Select(f => new XElement(Name("flag"), new XAttribute("record", f.Key.ToString()), new XAttribute("kind", f.Value))));

    /// <summary>The flags; one that does not read is skipped and the first of a repeat kept.</summary>
    public static IReadOnlyDictionary<FormKey, FlagKind> FromXml(XElement root)
    {
        var flags = new Dictionary<FormKey, FlagKind>();
        foreach (var flag in root.Elements(Name("flag")))
        {
            if (FormKey.TryFactory((string?)flag.Attribute("record"), out var record)
                && Enum.TryParse<FlagKind>((string?)flag.Attribute("kind"), out var kind) && Enum.IsDefined(kind) && kind != FlagKind.None)
            {
                flags.TryAdd(record, kind);
            }
        }
        return flags;
    }
}
