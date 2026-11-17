// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Projects;

/// <summary>Reads and writes <c>.patchstudio</c> project files.</summary>
public static class ProjectFile
{
    public const string Extension = ".patchstudio";

    private static readonly XNamespace Namespace = "urn:patchstudio:project";

    private static readonly XmlFormat Format = new(
        Namespace + "project",
        XmlSchemas.FromResource(typeof(ProjectFile).Assembly, "PatchStudio.Core.Projects.project.xsd"),
        []);

    /// <exception cref="InvalidDataException">The file is not a project this version can read.</exception>
    public static LoadedProject Load(string path)
    {
        var loaded = Format.Load(path);
        var id = (string?)loaded.Root.Element(Namespace + "modlist")?.Attribute("id");
        return Guid.TryParse(id, out var modlistId)
            ? new LoadedProject(new Project(modlistId), loaded.FromNewerVersion)
            : throw new InvalidDataException($"{path}: no modlist");
    }

    /// <exception cref="InvalidOperationException">The file on disk was written by a newer version.</exception>
    public static void Save(string path, Project project) =>
        Format.Save(path, new XElement(Namespace + "project", new XElement(Namespace + "modlist", new XAttribute("id", project.ModlistId))));
}
