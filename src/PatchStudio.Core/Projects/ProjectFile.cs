// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Export;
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

    private static Result<LoadedProject> Read(string path, LoadedXml loaded)
    {
        var id = (string?)loaded.Root.Element(Name("modlist"))?.Attribute("id");
        if (!Guid.TryParse(id, out var modlistId))
        {
            return new UnreadablePart(path, DocumentPart.ProjectModlist);
        }
        var actions = loaded.Root.Element(Name("actions"))?.Elements().Select(ActionXml.FromXml).ToList() ?? [];
        if (!loaded.FromNewerVersion && actions.Contains(null))
        {
            return new UnreadablePart(path, DocumentPart.ProjectAction);
        }
        // an entry that does not read is skipped and the first of a repeat kept, as a newer version's file is not checked against the schema
        var formats = new Dictionary<EditType, string>();
        foreach (var format in loaded.Root.Element(Name("formats"))?.Elements(Name("format")) ?? [])
        {
            if (((string?)format.Attribute("kind"), (string?)format.Attribute("recordType"), (string?)format.Attribute("writer")) is ({ } kind, { } recordType, { } writer))
            {
                formats.TryAdd(new EditType(kind, recordType), writer);
            }
        }
        var keywordIds = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        foreach (var keyword in loaded.Root.Element(Name("keywordIds"))?.Elements(Name("keyword")) ?? [])
        {
            if ((string?)keyword.Attribute("editorId") is { } editorId && uint.TryParse((string?)keyword.Attribute("id"), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var keywordId))
            {
                keywordIds.TryAdd(editorId, keywordId);
            }
        }
        var recordTypes = new Dictionary<FormKey, string>();
        foreach (var record in loaded.Root.Element(Name("recordTypes"))?.Elements(Name("record")) ?? [])
        {
            if (FormKey.TryFactory((string?)record.Attribute("form"), out var form) && (string?)record.Attribute("type") is { Length: > 0 } type)
            {
                recordTypes.TryAdd(form, type);
            }
        }
        return Result.Ok(new LoadedProject(new Project(modlistId, [.. actions.OfType<ProjectAction>()]) { Formats = formats, KeywordIds = keywordIds, RecordTypes = recordTypes, PluginsOnly = loaded.Root.Element(Name("pluginsOnly")) is not null }, loaded.FromNewerVersion));
    }

    /// <exception cref="ProblemException">With <see cref="WrittenByNewer"/>: the file on disk was written by a newer version.</exception>
    public static void Save(string path, Project project) =>
        XmlFormat.Save(path, new XElement(
            Name("project"),
            new XElement(Name("modlist"), new XAttribute("id", project.ModlistId)),
            new XElement(Name("actions"), project.Actions.Select(ActionXml.ToXml)),
            project.Formats.Count == 0
                ? null
                : new XElement(
                    Name("formats"),
                    project.Formats.OrderBy(f => f.Key.RecordType, StringComparer.Ordinal).ThenBy(f => f.Key.Kind, StringComparer.Ordinal).Select(f => new XElement(
                        Name("format"), new XAttribute("kind", f.Key.Kind), new XAttribute("recordType", f.Key.RecordType), new XAttribute("writer", f.Value)))),
            project.KeywordIds.Count == 0
                ? null
                : new XElement(
                    Name("keywordIds"),
                    project.KeywordIds.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase).Select(k => new XElement(
                        Name("keyword"), new XAttribute("editorId", k.Key), new XAttribute("id", k.Value.ToString("X6", CultureInfo.InvariantCulture))))),
            project.RecordTypes.Count == 0
                ? null
                : new XElement(
                    Name("recordTypes"),
                    project.RecordTypes.OrderBy(r => r.Key.ToString(), StringComparer.Ordinal).Select(r => new XElement(
                        Name("record"), new XAttribute("form", r.Key.ToString()), new XAttribute("type", r.Value)))),
            project.PluginsOnly ? new XElement(Name("pluginsOnly")) : null));
}
