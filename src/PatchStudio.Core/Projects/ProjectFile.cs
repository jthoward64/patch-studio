// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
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
        return new LoadedProject(new Project(modlistId, [.. actions.OfType<ProjectAction>()]), loaded.FromNewerVersion);
    }

    /// <exception cref="InvalidOperationException">The file on disk was written by a newer version.</exception>
    public static void Save(string path, Project project) =>
        Format.Save(path, new XElement(
            Name("project"),
            new XElement(Name("modlist"), new XAttribute("id", project.ModlistId)),
            new XElement(Name("actions"), project.Actions.Select(ActionXml.ToXml))));

    // version 1 stored only the modlist
    private static XElement AddActions(XElement root)
    {
        root.Add(new XElement(Name("actions")));
        return root;
    }
}
