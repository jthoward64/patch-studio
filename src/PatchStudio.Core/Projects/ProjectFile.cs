// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Documents;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>Reads and writes <c>.patchstudio</c> project files.</summary>
public static class ProjectFile
{
    public const string Extension = ".patchstudio";

    private static readonly XmlFormat Format = new(
        Name("project"),
        XmlSchemas.FromResource(typeof(ProjectFile).Assembly, "PatchStudio.Core.Projects.project.xsd"));

    /// <returns>A problem when the file is not a project this version can read.</returns>
    public static Result<LoadedProject> Load(string path) => Format.Load(path).Then(loaded => Read(path, loaded));

    // a newer version's file is not checked against the schema, so what does not read in it is skipped and the first of a repeat kept
    private static Result<LoadedProject> Read(string path, LoadedXml loaded)
    {
        var root = loaded.Root;
        var lenient = loaded.FromNewerVersion;
        ModlistIdentity? modlist = null;
        if (root.Element(Name("modlist")) is { } identity && (modlist = ModlistIdentityXml.FromXml(identity)) is null && !lenient)
        {
            return new UnreadablePart(path, DocumentPart.ProjectModlist);
        }
        var layers = root.Element(Name("layers"))?.Elements(Name("layer")).Select(l => LayerXml.FromXml(l, lenient)).ToList() ?? [];
        if (!lenient && layers.Contains(null))
        {
            return new UnreadablePart(path, DocumentPart.ProjectAction);
        }
        var outputs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var output in root.Element(Name("outputs"))?.Elements(Name("output")) ?? [])
        {
            if (((string?)output.Attribute("target"), (string?)output.Attribute("name")) is ({ } target, { } name))
            {
                outputs.TryAdd(target, name);
            }
        }
        var keywordIds = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        foreach (var keyword in root.Element(Name("keywordIds"))?.Elements(Name("keyword")) ?? [])
        {
            if ((string?)keyword.Attribute("editorId") is { } editorId && uint.TryParse((string?)keyword.Attribute("id"), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var keywordId))
            {
                keywordIds.TryAdd(editorId, keywordId);
            }
        }
        var project = new Project(
            (string?)root.Attribute("name") ?? Path.GetFileNameWithoutExtension(path),
            modlist,
            [.. layers.OfType<RulesLayer>().DistinctBy(l => l.Id, StringComparer.Ordinal)],
            root.Element(Name("stack")) is { } stack ? StackXml.FromXml(stack) : [],
            (string?)root.Attribute("activeLayer"))
        {
            OutputNames = outputs,
            PluginAnchor = ModKey.TryFromFileName((string?)root.Attribute("pluginAnchor") ?? "", out var anchor) ? (ModKey?)anchor : null,
            LowerRange = (bool?)root.Attribute("lowerRange"),
            KeywordIds = keywordIds,
        };
        return Result.Ok(new LoadedProject(project, loaded.FromNewerVersion));
    }

    /// <exception cref="ProblemException">With <see cref="WrittenByNewer"/>: the file on disk was written by a newer version.</exception>
    public static void Save(string path, Project project) =>
        XmlFormat.Save(path, new XElement(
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
            StackXml.ToXml(project.Stack),
            new XElement(Name("layers"), project.Layers.OrderBy(l => l.Id, StringComparer.Ordinal).Select(LayerXml.ToXml)),
            project.KeywordIds.Count == 0
                ? null
                : new XElement(
                    Name("keywordIds"),
                    project.KeywordIds.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase).Select(k => new XElement(
                        Name("keyword"), new XAttribute("editorId", k.Key), new XAttribute("id", k.Value.ToString("X6", CultureInfo.InvariantCulture)))))));
}
