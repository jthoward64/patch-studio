// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>A Merged Lists layer's mark, in its file.</summary>
internal static class ListMergingXml
{
    public const string Element = "merging";

    public static XElement ToXml() => new(Name(Element));
}
