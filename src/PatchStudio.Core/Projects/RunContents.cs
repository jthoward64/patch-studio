// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Projects;

/// <summary>A generated layer's content as a project folder keeps it under <c>runs/</c>: <c>&lt;hash&gt;.xml</c>, and beside it a folder of its stored
/// records and files, the hash taken over the records and the file, which lists the files with their own hashes.</summary>
internal static class RunContents
{
    private const string Records = "records";

    /// <summary>Content serialised once, ready to take its place.</summary>
    /// <param name="Name">What it is kept under.</param>
    /// <param name="Xml">The content file's bytes.</param>
    /// <param name="Files">The layer's files, by the name of the folder for them.</param>
    /// <param name="Staging">The folder its records were written into; null when it has none.</param>
    public sealed record Staged(string Name, byte[] Xml, IReadOnlyList<(string Name, LayerFiles Files)> Files, StagingFolder? Staging) : IDisposable
    {
        public void Dispose() => Staging?.Dispose();
    }

    /// <summary>Where files of the content named so are.</summary>
    /// <param name="runs">The folder of contents.</param>
    /// <param name="name">The content's name.</param>
    /// <param name="files">The name of the folder for them.</param>
    public static string FilesOf(string runs, string name, string files) => Path.Combine(runs, name, files);

    /// <summary>Writes the layer's records into a staging folder under <paramref name="runs"/> and names the content by a hash of them and its
    /// file, unless it already has a name.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "what is staged owns its folder")]
    public static Staged Stage(string runs, RulesLayer layer)
    {
        var xml = XmlFormat.Bytes(LayerXml.RunContentXml(layer));
        if (layer.Carried.Count == 0)
        {
            return new Staged(LayerXml.ContentHash(layer) ?? Hash(xml, null), xml, [.. layer.Held], null);
        }
        var staging = new StagingFolder(runs);
        try
        {
            var records = Path.Combine(staging.Path, Records);
            StoredRecords.Write(layer.Carried, records);
            return new Staged(LayerXml.ContentHash(layer) ?? Hash(xml, records), xml, [.. layer.Held], staging);
        }
        catch
        {
            staging.Dispose();
            throw;
        }
    }

    /// <summary>Moves the staged records into place and, when asked, the layer's files; what is in place already is left. The content stands once
    /// <see cref="Name"/> writes its file.</summary>
    public static void Place(string runs, Staged staged, bool files)
    {
        var folder = Path.Combine(runs, staged.Name);
        // what a save that never finished left, which no content file vouches for
        if (Directory.Exists(folder) && !File.Exists(folder + ".xml") && !LayerFolder.Held(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
        if (staged.Staging is { } written && !Directory.Exists(folder))
        {
            Directory.Move(Path.Combine(written.Path, Records), folder);
        }
        foreach (var (name, held) in files ? staged.Files : [])
        {
            Directory.CreateDirectory(folder);
            held.KeepAt(FilesOf(runs, staged.Name, name));
        }
    }

    /// <summary>Writes the content file, once all it names is in place.</summary>
    public static void Name(string runs, Staged staged)
    {
        var file = Path.Combine(runs, staged.Name + ".xml");
        if (!File.Exists(file))
        {
            XmlFormat.Write(file, staged.Xml);
        }
    }

    /// <summary>Whether the folder holds the layer's content whole under the name: its file, its records when it has any, and its files where they are.</summary>
    public static bool Holds(string runs, string name, RulesLayer layer, bool files) =>
        File.Exists(Path.Combine(runs, name + ".xml"))
        && (layer.Carried.Count == 0 || Directory.Exists(Path.Combine(runs, name)))
        && (!files || layer.Held.All(h => h.Files.Content is not LayerFolder held || held.Location == FilesOf(runs, name, h.Name)));

    private static string Hash(byte[] xml, string? records)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(xml);
        foreach (var file in records is null ? Enumerable.Empty<string>() : Directory.EnumerateFiles(records, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(records!, file)));
            hash.AppendData(File.ReadAllBytes(file));
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset())[..32];
    }
}
