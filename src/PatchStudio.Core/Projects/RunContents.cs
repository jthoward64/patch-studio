// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Projects;

/// <summary>A generated layer's content as a project folder keeps it under <c>runs/</c>: <c>&lt;hash&gt;.xml</c>, and beside it a folder of its stored
/// records and files, the hash taken over all of it.</summary>
internal static class RunContents
{
    // folders a save writes the records and files into before they take their place
    public const string Staging = ".staging-";

    /// <summary>Content serialised once, ready to take its place.</summary>
    /// <param name="Name">What it is kept under.</param>
    /// <param name="Xml">The content file's bytes.</param>
    /// <param name="Folder">The folder its records and files were written into; null when it has none.</param>
    public sealed record Staged(string Name, byte[] Xml, string? Folder);

    /// <summary>Writes the layer's records and files into a staging folder under <paramref name="runs"/> and names the content by a hash of them and its
    /// file, unless it already has a name.</summary>
    public static Staged Stage(string runs, RulesLayer layer)
    {
        var xml = XmlFormat.Bytes(LayerXml.RunContentXml(layer));
        var staged = Path.Combine(runs, Staging + Guid.NewGuid().ToString("N"));
        if (layer.Carried.Count > 0)
        {
            StoredRecords.Write(layer.Carried, staged);
        }
        if (layer.Files.Count > 0)
        {
            LayerFiles.Write(layer.Files, Path.Combine(staged, "files"));
        }
        var folder = Directory.Exists(staged) ? staged : null;
        return new Staged(LayerXml.ContentHash(layer) ?? Hash(xml, folder), xml, folder);
    }

    /// <summary>Moves the staged records and files into place, then writes the content file, so a content file stands only once all it names does;
    /// what is in place already is left.</summary>
    public static void Place(string runs, Staged staged)
    {
        var file = Path.Combine(runs, staged.Name + ".xml");
        if (File.Exists(file))
        {
            return;
        }
        var folder = Path.Combine(runs, staged.Name);
        if (staged.Folder is { } written && !Directory.Exists(folder))
        {
            Directory.Move(written, folder);
        }
        XmlFormat.Write(file, staged.Xml);
    }

    private static string Hash(byte[] xml, string? folder)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(xml);
        foreach (var file in folder is null ? Enumerable.Empty<string>() : Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(folder!, file)));
            hash.AppendData(File.ReadAllBytes(file));
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset())[..32];
    }
}
