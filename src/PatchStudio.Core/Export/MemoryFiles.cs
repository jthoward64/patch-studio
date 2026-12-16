// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <summary>Files written into memory by their path in the data folder, paths compared ignoring case and slash direction.</summary>
public sealed class MemoryFiles : IWrittenFiles
{
    private readonly Dictionary<string, (string Path, byte[] Content)> _files = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Each file's content by the path it was last written under, with forward slashes.</summary>
    public IReadOnlyDictionary<string, byte[]> Files => _files.Values.ToDictionary(f => Key(f.Path), f => f.Content, StringComparer.OrdinalIgnoreCase);

    /// <exception cref="ArgumentException">The path is rooted or leads out of the data folder.</exception>
    public void Write(string path, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!Inside(path))
        {
            throw new ArgumentException($"{path} leads out of the data folder", nameof(path));
        }
        _files[Key(path)] = (path, content);
    }

    /// <summary>The content written at the path; null for none.</summary>
    public byte[]? Read(string path) => _files.TryGetValue(Key(path), out var file) ? file.Content : null;

    /// <summary>Forgets the file at the path.</summary>
    public void Remove(string path) => _files.Remove(Key(path));

    /// <summary>Whether the path names a file inside the data folder one way only: relative on every system, with no empty, <c>.</c> or
    /// <c>..</c> part.</summary>
    public static bool Inside(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.Length > 0 && !Path.IsPathRooted(path) && !path.Contains(':', StringComparison.Ordinal)
            && path.Split('/', '\\').All(part => part is not ("" or "." or ".."));
    }

    private static string Key(string path) => path.Replace('\\', '/');
}
