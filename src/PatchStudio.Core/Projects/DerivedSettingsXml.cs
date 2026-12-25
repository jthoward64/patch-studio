// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>What a derived layer works out, in its file.</summary>
internal static class DerivedSettingsXml
{
    public const string Element = "derived";

    public static XElement ToXml(DerivedSettings settings) => new(Name(Element), new XAttribute("kind", settings.Kind.ToString()), FieldPicksXml.ToXml(settings.Picks));

    public static DerivedSettings? FromXml(XElement element) =>
        Enum.TryParse<DerivedLayer>((string?)element.Attribute("kind"), out var kind) && Enum.IsDefined(kind) ? new(kind) { Picks = FieldPicksXml.FromXml(element) } : null;
}
