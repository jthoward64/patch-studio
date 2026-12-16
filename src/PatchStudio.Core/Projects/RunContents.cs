// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Projects;

/// <summary>A generated layer's content as a project folder keeps it under <c>runs/</c>: <c>&lt;hash&gt;.xml</c>, and beside it a folder of its stored
/// records and files, the hash taken over all of it.</summary>
internal static class RunContents
{
    // folders a save writes the records and files into before they take their place, named .staging-<process>-<guid>
    public const string Staging = ".staging-";

    // staging folders of saves running in this process
    private static readonly ConcurrentDictionary<string, byte> Running = new(StringComparer.Ordinal);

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
        var staged = Path.Combine(runs, $"{Staging}{Environment.ProcessId}-{Guid.NewGuid():N}");
        Running[staged] = 0;
        try
        {
            if (layer.Carried.Count > 0)
            {
                StoredRecords.Write(layer.Carried, staged);
            }
            if (layer.Files.Count > 0)
            {
                LayerFiles.Write(layer.Files, Path.Combine(staged, "files"));
            }
        }
        catch
        {
            Done(staged);
            throw;
        }
        var folder = Directory.Exists(staged) ? staged : null;
        if (folder is null)
        {
            Running.TryRemove(staged, out _);
        }
        return new Staged(LayerXml.ContentHash(layer) ?? Hash(xml, folder), xml, folder);
    }

    /// <summary>Moves the staged records and files into place, then writes the content file, so a content file stands only once all it names does;
    /// what is in place already is left.</summary>
    public static void Place(string runs, Staged staged)
    {
        var folder = Path.Combine(runs, staged.Name);
        if (staged.Folder is { } written && !Directory.Exists(folder))
        {
            Directory.Move(written, folder);
        }
        var file = Path.Combine(runs, staged.Name + ".xml");
        if (!File.Exists(file))
        {
            XmlFormat.Write(file, staged.Xml);
        }
    }

    /// <summary>Whether the folder holds the layer's content whole under the name: its file, and its records and files when it has any.</summary>
    public static bool Holds(string runs, string name, RulesLayer layer) =>
        File.Exists(Path.Combine(runs, name + ".xml")) && ((layer.Carried.Count == 0 && layer.Files.Count == 0) || Directory.Exists(Path.Combine(runs, name)));

    /// <summary>Removes what the staging left that did not take its place; the folder is no save's in this process from then on.</summary>
    public static void Done(string staged)
    {
        if (Directory.Exists(staged))
        {
            Directory.Delete(staged, recursive: true);
        }
        Running.TryRemove(staged, out _);
    }

    /// <summary>Whether a folder under <c>runs/</c> is a staging folder no running save writes into: one this process's saves no longer hold, or a
    /// process that has ended left.</summary>
    public static bool Left(string folder)
    {
        var name = Path.GetFileName(folder);
        if (!name.StartsWith(Staging, StringComparison.Ordinal))
        {
            return false;
        }
        var dash = name.IndexOf('-', Staging.Length, StringComparison.Ordinal);
        if (dash < 0 || !int.TryParse(name.AsSpan(Staging.Length, dash - Staging.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var process))
        {
            return true;
        }
        return process == Environment.ProcessId ? !Running.ContainsKey(folder) : !Alive(process);
    }

    private static bool Alive(int process)
    {
        try
        {
            using var found = System.Diagnostics.Process.GetProcessById(process);
            return !found.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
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
