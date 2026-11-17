// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Modlists.Storage;

/// <summary>The user's modlists, kept in one XML file.</summary>
public static class ModlistStore
{
    private static readonly XmlFormat Format = new(
        ModlistXml.Namespace + "modlists",
        XmlSchemas.FromResource(typeof(ModlistStore).Assembly, "PatchStudio.Core.Modlists.Storage.modlists.xsd"),
        []);

    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatchStudio", "modlists.xml");

    /// <returns>No modlists when the file does not exist yet.</returns>
    /// <exception cref="InvalidDataException">The file is not a modlists file this version can read.</exception>
    public static StoredModlists Load(string path)
    {
        if (!File.Exists(path))
        {
            return new StoredModlists([], [], ReadOnly: false);
        }
        var loaded = Format.Load(path);
        var modlists = loaded.Root.Elements(ModlistXml.Modlist).Select(ModlistXml.FromXml).ToList();
        var starred = loaded.Root.Elements(ModlistXml.Discovered).Select(ModlistXml.StarredFromXml).ToList();
        if (!loaded.FromNewerVersion && (modlists.Contains(null) || starred.Contains(null)))
        {
            throw new InvalidDataException($"{path}: a modlist could not be read");
        }
        return new StoredModlists([.. modlists.OfType<Modlist>()], [.. starred.OfType<Guid>()], loaded.FromNewerVersion);
    }

    /// <remarks><see cref="StoredModlists.ReadOnly"/> is not saved.</remarks>
    /// <exception cref="InvalidOperationException">The file on disk was written by a newer version.</exception>
    public static void Save(string path, StoredModlists modlists) =>
        Format.Save(path, new XElement(
            ModlistXml.Namespace + "modlists",
            modlists.Modlists.Select(ModlistXml.ToXml),
            modlists.StarredDiscovered.Select(ModlistXml.StarredToXml)));
}
