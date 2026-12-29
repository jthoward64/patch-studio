// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Export;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>A project's <c>project.xml</c>: everything but its layers' content and its IDs.</summary>
internal static class ManifestXml
{
    public static XElement ToXml(Project project) => new(
        Name("project"),
        new XAttribute("id", project.Id),
        new XAttribute("name", project.Name),
        project.LowerRange is { } lower ? new XAttribute("lowerRange", lower) : null,
        project.PluginsOnly ? new XAttribute("pluginsOnly", true) : null,
        project.CacheBuildData ? null : new XAttribute("cacheBuildData", false),
        project.OutfitPrefix.Length > 0 ? new XAttribute("outfitPrefix", project.OutfitPrefix) : null,
        project.Modlist is { } modlist ? ModlistIdentityXml.ToXml(modlist) : null,
        project.OutputNames.Count == 0
            ? null
            : new XElement(
                Name("outputs"),
                project.OutputNames.OrderBy(o => o.Key, StringComparer.Ordinal).Select(o => new XElement(
                    Name("output"), new XAttribute("target", o.Key), new XAttribute("name", o.Value)))),
        project.LastExport is { } export ? ExportXml(export) : null,
        StackXml.ToXml(project.Stack));

    private static XElement ExportXml(ExportSettings export) => new(
        Name("export"),
        new XAttribute("folder", export.Folder),
        new XAttribute("name", export.Name),
        new XAttribute("format", export.Format),
        new XAttribute("zip", export.Zip),
        new XAttribute("split", export.Split),
        new XAttribute("light", export.Light),
        export.SpreadNew is { } spread ? new XAttribute("spreadNew", spread) : null);

    // a newer version's format this one lacks leaves the settings unread
    private static ExportSettings? Export(XElement? export) =>
        export is not null && Enum.TryParse<ExportFormat>((string?)export.Attribute("format"), out var format)
            ? new ExportSettings(
                (string?)export.Attribute("folder") ?? "",
                (string?)export.Attribute("name") ?? "",
                format,
                (bool?)export.Attribute("zip") ?? false,
                (bool?)export.Attribute("split") ?? true,
                (bool?)export.Attribute("light") ?? true,
                (bool?)export.Attribute("spreadNew"))
            : null;

    /// <param name="root">The manifest.</param>
    /// <param name="lenient">Whether what does not read is skipped, as in a file a newer version wrote, rather than failing the manifest.</param>
    /// <param name="fallbackName">The name when the manifest gives none.</param>
    /// <returns>The project without layers or IDs; null when its modlist does not read.</returns>
    public static Project? FromXml(XElement root, bool lenient, string fallbackName)
    {
        ModlistIdentity? modlist = null;
        if (root.Element(Name("modlist")) is { } identity && (modlist = ModlistIdentityXml.FromXml(identity)) is null && !lenient)
        {
            return null;
        }
        var outputs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var output in root.Element(Name("outputs"))?.Elements(Name("output")) ?? [])
        {
            if (((string?)output.Attribute("target"), (string?)output.Attribute("name")) is ({ } target, { } name))
            {
                outputs.TryAdd(target, name);
            }
        }
        return new Project(
            (string?)root.Attribute("name") ?? fallbackName,
            modlist,
            [],
            root.Element(Name("stack")) is { } stack ? StackXml.FromXml(stack) : [])
        {
            Id = (Guid)root.Attribute("id")!,
            OutputNames = outputs,
            LowerRange = (bool?)root.Attribute("lowerRange"),
            PluginsOnly = (bool?)root.Attribute("pluginsOnly") ?? false,
            CacheBuildData = (bool?)root.Attribute("cacheBuildData") ?? true,
            OutfitPrefix = (string?)root.Attribute("outfitPrefix") ?? "",
            LastExport = Export(root.Element(Name("export"))),
        };
    }
}
