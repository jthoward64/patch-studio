// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Core.Projects;

internal static class ProjectXmlNames
{
    public static readonly XNamespace Namespace = "urn:patchstudio:project";

    public static XName Name(string local) => Namespace + local;
}
