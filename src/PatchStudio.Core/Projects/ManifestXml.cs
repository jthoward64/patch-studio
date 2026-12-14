// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>A project's <c>project.xml</c>: everything but its layers' content and its IDs.</summary>
internal static class ManifestXml
{
    public static XElement ToXml(Project project) => new(
        Name("project"),
        new XAttribute("name", project.Name),
        project.ActiveLayer is { } active ? new XAttribute("activeLayer", active) : null,
        project.PluginAnchor is { } anchor ? new XAttribute("pluginAnchor", anchor.FileName.String) : null,
        project.LowerRange is { } lower ? new XAttribute("lowerRange", lower) : null,
        project.Modlist is { } modlist ? ModlistIdentityXml.ToXml(modlist) : null,
        project.OutputNames.Count == 0
            ? null
            : new XElement(
                Name("outputs"),
                project.OutputNames.OrderBy(o => o.Key, StringComparer.Ordinal).Select(o => new XElement(
                    Name("output"), new XAttribute("target", o.Key), new XAttribute("name", o.Value)))),
        StackXml.ToXml(project.Stack));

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
            root.Element(Name("stack")) is { } stack ? StackXml.FromXml(stack) : [],
            (string?)root.Attribute("activeLayer"))
        {
            OutputNames = outputs,
            PluginAnchor = ModKey.TryFromFileName((string?)root.Attribute("pluginAnchor") ?? "", out var anchor) ? (ModKey?)anchor : null,
            LowerRange = (bool?)root.Attribute("lowerRange"),
        };
    }
}
