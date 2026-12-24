// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Core.Projects;

/// <summary>The files of a project's folders as this session last read or wrote them: each one's size and time then, and the part of the project it held,
/// by instance.</summary>
internal sealed class SavedFiles
{
    private readonly ConcurrentDictionary<string, (WeakReference<object>? Part, long Length, DateTime Written)> _files = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> _folders = new(StringComparer.Ordinal);

    /// <summary>The files and folders as they stand, to be taken before any is read so that one changed meanwhile is told.</summary>
    /// <param name="files">Full paths.</param>
    /// <param name="folders">Full paths.</param>
    public static SavedFiles Standing(IEnumerable<string> files, IEnumerable<string> folders)
    {
        var saved = new SavedFiles();
        foreach (var file in files)
        {
            saved.Keep(file);
        }
        foreach (var folder in folders)
        {
            saved.KeepFolder(folder);
        }
        return saved;
    }

    /// <summary>Whether the file holds the part as it was read or written, unchanged on disk since.</summary>
    public bool Holds(string path, object part) =>
        _files.TryGetValue(path, out var held) && held.Part is { } known && known.TryGetTarget(out var kept) && ReferenceEquals(kept, part) && Same(path, held.Length, held.Written);

    /// <summary>Whether nothing else has written the file: it is as last read or written, or not there.</summary>
    public bool Stands(string path) => !File.Exists(path) || (_files.TryGetValue(path, out var held) && Same(path, held.Length, held.Written));

    /// <summary>Whether the folder was there when the project was read, was written since, or is named for a file that was.</summary>
    public bool Knows(string folder) => _folders.ContainsKey(folder) || _files.ContainsKey(folder + ".xml");

    /// <summary>Notes what part of the project a file was read as.</summary>
    public void Read(string path, object part)
    {
        if (_files.TryGetValue(path, out var held))
        {
            _files[path] = held with { Part = new WeakReference<object>(part) };
        }
    }

    /// <summary>Notes the file as it stands on disk now.</summary>
    /// <param name="path">The file.</param>
    /// <param name="part">The part of the project it holds; null for none.</param>
    public void Keep(string path, object? part = null)
    {
        if (new FileInfo(path) is { Exists: true } now)
        {
            _files[path] = (part is null ? null : new WeakReference<object>(part), now.Length, now.LastWriteTimeUtc);
        }
    }

    public void KeepFolder(string folder) => _folders[folder] = 0;

    public void Forget(string path)
    {
        _files.TryRemove(path, out _);
        _folders.TryRemove(path, out _);
    }

    private static bool Same(string path, long length, DateTime written) =>
        new FileInfo(path) is { Exists: true } now && now.Length == length && now.LastWriteTimeUtc == written;
}
