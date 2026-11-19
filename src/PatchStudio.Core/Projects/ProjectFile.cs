// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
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
        XmlSchemas.FromResource(typeof(ProjectFile).Assembly, "PatchStudio.Core.Projects.project.xsd"),
        [AddActions]);

    /// <exception cref="InvalidDataException">The file is not a project this version can read.</exception>
    public static LoadedProject Load(string path)
    {
        var loaded = Format.Load(path);
        var id = (string?)loaded.Root.Element(Name("modlist"))?.Attribute("id");
        if (!Guid.TryParse(id, out var modlistId))
        {
            throw new InvalidDataException($"{path}: no modlist");
        }
        var actions = loaded.Root.Element(Name("actions"))?.Elements().Select(ActionXml.FromXml).ToList() ?? [];
        if (!loaded.FromNewerVersion && actions.Contains(null))
        {
            throw new InvalidDataException($"{path}: an action could not be read");
        }
        var formats = (loaded.Root.Element(Name("formats"))?.Elements(Name("format")) ?? [])
            .ToDictionary(f => new EditType((string)f.Attribute("kind")!, (string)f.Attribute("recordType")!), f => (string)f.Attribute("writer")!);
        var keywordIds = (loaded.Root.Element(Name("keywordIds"))?.Elements(Name("keyword")) ?? [])
            .ToDictionary(k => (string)k.Attribute("editorId")!, k => uint.Parse((string)k.Attribute("id")!, NumberStyles.HexNumber, CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase);
        return new LoadedProject(new Project(modlistId, [.. actions.OfType<ProjectAction>()]) { Formats = formats, KeywordIds = keywordIds }, loaded.FromNewerVersion);
    }

    /// <exception cref="InvalidOperationException">The file on disk was written by a newer version.</exception>
    public static void Save(string path, Project project) =>
        Format.Save(path, new XElement(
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
                        Name("keyword"), new XAttribute("editorId", k.Key), new XAttribute("id", k.Value.ToString("X6", CultureInfo.InvariantCulture)))))));

    // version 1 stored only the modlist
    private static XElement AddActions(XElement root)
    {
        root.Add(new XElement(Name("actions")));
        return root;
    }
}
