// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Xml;
using System.Xml.Schema;

namespace PatchStudio.Core.Documents;

public static class XmlSchemas
{
    private const string SharedTypes = "PatchStudio.Core.Documents.types.xsd";

    /// <summary>A schema with the shared types (<c>urn:patchstudio:types</c>) it may import.</summary>
    /// <param name="assembly">The assembly embedding the schema.</param>
    /// <param name="resource">The schema's manifest resource name.</param>
    public static XmlSchemaSet FromResource(Assembly assembly, string resource)
    {
        var set = new XmlSchemaSet();
        Add(set, typeof(XmlSchemas).Assembly, SharedTypes);
        Add(set, assembly, resource);
        set.Compile();
        return set;
    }

    private static void Add(XmlSchemaSet set, Assembly assembly, string resource)
    {
        using var stream = assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"No embedded schema {resource}");
        using var reader = XmlReader.Create(stream);
        set.Add(null, reader);
    }
}
