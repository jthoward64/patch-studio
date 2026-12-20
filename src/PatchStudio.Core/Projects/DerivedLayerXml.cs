// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>A derived layer's mark, in its file.</summary>
internal static class DerivedLayerXml
{
    public const string Element = "derived";

    public static XElement ToXml(DerivedLayer kind, FieldPicks picks) => new(Name(Element), new XAttribute("kind", kind.ToString()), FieldPicksXml.ToXml(picks));

    public static DerivedLayer? FromXml(XElement element) =>
        Enum.TryParse<DerivedLayer>((string?)element.Attribute("kind"), out var kind) && Enum.IsDefined(kind) ? kind : null;
}
