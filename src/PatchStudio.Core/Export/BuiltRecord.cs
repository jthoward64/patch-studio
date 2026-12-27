// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>The list of built parts a mod's folder holds.</summary>
internal static class BuiltRecord
{
    public static IReadOnlyDictionary<string, BuiltPart> None { get; } = new Dictionary<string, BuiltPart>();

    /// <returns>The parts by key; null when there is no list at the path, or none that reads.</returns>
    public static IReadOnlyDictionary<string, BuiltPart>? Read(string path)
    {
        if (!File.Exists(path) || Untrusted.Try(() => XDocument.Load(path)) is not { Root: { } root })
        {
            return null;
        }
        Dictionary<string, BuiltPart> parts = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var part in root.Elements("part"))
        {
            var files = part.Elements("file").Select(FileOf).ToList();
            if (((string?)part.Attribute("key"), (string?)part.Attribute("recipe")) is not ({ } key, { } recipe) || files.Contains(null))
            {
                return null;
            }
            parts[key] = new BuiltPart(recipe, files.ToDictionary(f => f!.Value.Path, f => f!.Value.File, StringComparer.OrdinalIgnoreCase))
            {
                Layer = (string?)part.Attribute("layer") ?? "",
                Failed = (string?)part.Attribute("failed"),
            };
        }
        return parts;
    }

    /// <summary>Writes the list, which lasts once this returns.</summary>
    public static void Write(string path, IReadOnlyDictionary<string, BuiltPart> parts)
    {
        var root = new XElement("built", parts.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase).Select(p => new XElement(
            "part", new XAttribute("key", p.Key), new XAttribute("layer", p.Value.Layer), new XAttribute("recipe", p.Value.Recipe),
            p.Value.Failed is { } failed ? new XAttribute("failed", failed) : null,
            p.Value.Files.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase).Select(f => new XElement(
                "file", new XAttribute("path", f.Key), new XAttribute("size", f.Value.Size), new XAttribute("written", f.Value.Written.Ticks), new XAttribute("sha256", f.Value.Sha256))))));
        ReplacedFile.Write(path, temporary =>
        {
            new XDocument(root).Save(temporary);
            return null;
        });
        Disk.Flush([path]);
    }

    private static (string Path, LayerFile File)? FileOf(XElement file) =>
        (string?)file.Attribute("path") is { } path && MemoryFiles.Inside(path) && (string?)file.Attribute("sha256") is { } hash
        && long.TryParse((string?)file.Attribute("size"), CultureInfo.InvariantCulture, out var size)
        && long.TryParse((string?)file.Attribute("written"), CultureInfo.InvariantCulture, out var ticks) && ticks >= 0 && ticks <= DateTime.MaxValue.Ticks
            ? (path, new LayerFile(size, new DateTime(ticks, DateTimeKind.Utc), hash))
            : null;
}
