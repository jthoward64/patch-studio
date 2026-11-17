// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Xml;
using System.Xml.Schema;

namespace PatchStudio.Core.Documents;

public static class XmlSchemas
{
    /// <param name="assembly">The assembly embedding the schema.</param>
    /// <param name="resource">The schema's manifest resource name.</param>
    public static XmlSchemaSet FromResource(Assembly assembly, string resource)
    {
        using var stream = assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"No embedded schema {resource}");
        using var reader = XmlReader.Create(stream);
        var set = new XmlSchemaSet();
        set.Add(null, reader);
        set.Compile();
        return set;
    }
}
