// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VirtualFolder;

/// <summary>A virtual folder: files from anywhere on disk under paths of its own, and over them whatever is written, deleted and renamed in it, which
/// never reaches those files. Names are found in any case, and a name with backslashes is a path, as on Windows. Safe to use from many threads.</summary>
public sealed class Overlay
{
    private readonly Lock _tree = new();
    private readonly string _copies;
    // the files the folder started with that were deleted, or replaced by a rename
    private readonly List<Entry> _removed = [];
    private readonly HashSet<string> _missing = [with(StringComparer.OrdinalIgnoreCase)];
    private long _lastId;

    /// <param name="files">Each file's path in the folder and what is behind it. The last of one path is the one there, and a folder wins over
    /// a file of the same path.</param>
    /// <param name="copies">An empty folder for the content of files written to; the caller removes it.</param>
    public Overlay(IEnumerable<(string Path, FolderFile File)> files, string copies)
    {
        ArgumentNullException.ThrowIfNull(files);
        _copies = Path.GetFullPath(copies);
        Root = new Entry(++_lastId, "", null, null, folder: true, original: false);
        foreach (var (path, file) in files)
        {
            Place(path, file);
        }
    }

    /// <summary>The top folder.</summary>
    public Entry Root { get; }

    /// <summary>The entry of a name in a folder, or of a path from there; null when nothing has it.</summary>
    public Entry? Find(Entry folder, string name)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(name);
        lock (_tree)
        {
            return Walk(folder, Parts(name));
        }
    }

    /// <summary>As <see cref="Find"/> for a program, which <see cref="Reads"/> tells of when nothing has it.</summary>
    public Entry? LookUp(Entry folder, string name)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(name);
        lock (_tree)
        {
            var found = Walk(folder, Parts(name));
            if (found is null)
            {
                _missing.Add(PathOf(folder) + string.Join('/', Parts(name)));
            }
            return found;
        }
    }

    /// <summary>What a folder holds now, in no order.</summary>
    public IReadOnlyList<Entry> List(Entry folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        lock (_tree)
        {
            folder.Seen = true;
            return [.. folder.Children!.Values];
        }
    }

    /// <summary>Whether a folder holds anything, which does not count as listing it.</summary>
    public bool Holds(Entry folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        lock (_tree)
        {
            return folder.Children is { Count: > 0 };
        }
    }

    /// <summary>Opens a file.</summary>
    /// <exception cref="IOException">Its file on disk is gone or cannot be read.</exception>
    public OpenFile Open(Entry file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return new OpenFile(file, _copies);
    }

    /// <summary>Makes an empty file.</summary>
    /// <param name="folder">The folder to make it in, or to take the path from.</param>
    /// <param name="name">Its name, or a path whose folders are there.</param>
    /// <param name="made">The file, when it was made.</param>
    public Outcome CreateFile(Entry folder, string name, out Entry? made) => Create(folder, name, isFolder: false, out made);

    /// <summary>Makes an empty folder, and the folders missing above it: who gave a path with backslashes as one name saw none of them to make.</summary>
    /// <param name="folder">The folder to make it in, or to take the path from.</param>
    /// <param name="name">Its name, or a path.</param>
    /// <param name="made">The folder, when it was made.</param>
    public Outcome CreateFolder(Entry folder, string name, out Entry? made)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(name);
        made = null;
        lock (_tree)
        {
            var (parts, at) = (Parts(name), folder);
            foreach (var above in parts.SkipLast(1))
            {
                if (Create(at, above, isFolder: true, out _) is not (Outcome.Done or Outcome.Exists) and var failed)
                {
                    return failed;
                }
                at = Walk(at, [above])!;
            }
            return Create(at, parts.LastOrDefault(""), isFolder: true, out made);
        }
    }

    /// <summary>Deletes a file.</summary>
    public Outcome DeleteFile(Entry folder, string name) => Delete(folder, name, isFolder: false);

    /// <summary>Deletes an empty folder.</summary>
    public Outcome DeleteFolder(Entry folder, string name) => Delete(folder, name, isFolder: true);

    /// <summary>Moves a file or folder to another name, another folder or both.</summary>
    /// <param name="from">The folder it is in.</param>
    /// <param name="name">Its name there.</param>
    /// <param name="to">The folder it goes to.</param>
    /// <param name="newName">Its name there.</param>
    /// <param name="replace">Whether it replaces a file, or an empty folder, that has the name.</param>
    public Outcome Rename(Entry from, string name, Entry to, string newName, bool replace)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        lock (_tree)
        {
            if (Walk(from, Parts(name)) is not { Parent: { } parent } entry)
            {
                return Outcome.NotFound;
            }
            if (Target(to, newName, out var folder, out var last) is not Outcome.Done and var failed)
            {
                return failed;
            }
            for (var above = folder; above is not null; above = above.Parent)
            {
                if (above == entry)
                {
                    return Outcome.Invalid;
                }
            }
            if (folder.Children!.TryGetValue(last, out var there) && there != entry)
            {
                if (!replace)
                {
                    return Outcome.Exists;
                }
                if (Removable(there, entry.IsFolder) is not Outcome.Done and var kept)
                {
                    return kept;
                }
                Remove(there);
            }
            parent.Children!.Remove(entry.Name);
            (entry.Name, entry.Parent) = (last, folder);
            folder.Children![last] = entry;
            return Outcome.Done;
        }
    }

    /// <summary>What was done to the files since the folder was made.</summary>
    public FolderChanges Changes()
    {
        lock (_tree)
        {
            var written = new Dictionary<string, FolderFile>(StringComparer.OrdinalIgnoreCase);
            var away = new List<Entry>(_removed);
            Compare(Root, "", moved: false, written, away);
            return new FolderChanges(written, [.. away.Select(HomePath).Where(p => Walk(Root, Parts(p)) is not { IsFolder: false }).Order(StringComparer.Ordinal)]);
        }
    }

    /// <summary>What was looked at since the folder was made.</summary>
    public FolderReads Reads()
    {
        lock (_tree)
        {
            var (read, listed) = (_removed.Where(e => e.Seen).Select(HomePath).ToList(), new List<string>());
            Look(Root, read, listed);
            return new FolderReads([.. read.Order(StringComparer.Ordinal)], [.. _missing.Order(StringComparer.Ordinal)], [.. listed.Order(StringComparer.Ordinal)]);
        }
    }

    private static void Look(Entry folder, List<string> read, List<string> listed)
    {
        if (folder is { Seen: true } && (folder.Home is not null || folder.Parent is null))
        {
            listed.Add(folder.Parent is null ? "" : HomePath(folder));
        }
        foreach (var entry in folder.Children!.Values)
        {
            if (entry.IsFolder)
            {
                Look(entry, read, listed);
            }
            else if (entry is { Seen: true, Home: not null })
            {
                read.Add(HomePath(entry));
            }
        }
    }

    // ending with a slash, but for the top folder
    private static string PathOf(Entry folder) => folder.Parent is { } above ? $"{PathOf(above)}{folder.Name}/" : "";

    // moved: whether a folder above is not where it started
    private static void Compare(Entry folder, string path, bool moved, Dictionary<string, FolderFile> written, List<Entry> away)
    {
        foreach (var entry in folder.Children!.Values)
        {
            var elsewhere = moved || entry.Home != entry.Parent || entry.HomeName != entry.Name;
            if (entry.IsFolder)
            {
                Compare(entry, path + entry.Name + "/", elsewhere, written, away);
                continue;
            }
            if (elsewhere && entry.Home is not null)
            {
                away.Add(entry);
            }
            if (entry.Copy is not null || (elsewhere && !string.Equals(HomePath(entry), path + entry.Name, StringComparison.OrdinalIgnoreCase)))
            {
                written[path + entry.Name] = entry.Now();
            }
        }
    }

    private static string HomePath(Entry entry) => entry.Home is { HomeName: not null } folder ? $"{HomePath(folder)}/{entry.HomeName}" : entry.HomeName!;

    private void Place(string path, FolderFile file)
    {
        var parts = Parts(path);
        var folder = Root;
        foreach (var part in parts.AsSpan(..^1))
        {
            if (!folder.Children!.TryGetValue(part, out var next) || !next.IsFolder)
            {
                next = folder.Children[part] = new Entry(++_lastId, part, folder, null, folder: true, original: true);
            }
            folder = next;
        }
        if (!folder.Children!.TryGetValue(parts[^1], out var there) || !there.IsFolder)
        {
            folder.Children.Remove(parts[^1]);
            folder.Children[parts[^1]] = new Entry(++_lastId, parts[^1], folder, file, folder: false, original: true);
        }
    }

    private Outcome Create(Entry folder, string name, bool isFolder, out Entry? made)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(name);
        made = null;
        lock (_tree)
        {
            if (Target(folder, name, out var parent, out var last) is not Outcome.Done and var failed)
            {
                return failed;
            }
            if (parent.Children!.ContainsKey(last))
            {
                return Outcome.Exists;
            }
            made = new Entry(++_lastId, last, parent, null, isFolder, original: false);
            if (!isFolder)
            {
                made.Change(_copies, keepContent: false);
            }
            parent.Children[last] = made;
            return Outcome.Done;
        }
    }

    private Outcome Delete(Entry folder, string name, bool isFolder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(name);
        lock (_tree)
        {
            if (Walk(folder, Parts(name)) is not { Parent: not null } entry)
            {
                return Outcome.NotFound;
            }
            var outcome = Removable(entry, isFolder);
            if (outcome == Outcome.Done)
            {
                Remove(entry);
            }
            return outcome;
        }
    }

    private static Outcome Removable(Entry entry, bool asFolder) =>
        entry.IsFolder != asFolder ? entry.IsFolder ? Outcome.IsAFolder : Outcome.NotAFolder
        : entry.Children is { Count: > 0 } ? Outcome.NotEmpty
        : Outcome.Done;

    private void Remove(Entry entry)
    {
        entry.Parent!.Children!.Remove(entry.Name);
        entry.Parent = null;
        if (entry is { IsFolder: false, Home: not null })
        {
            _removed.Add(entry);
        }
    }

    // the folder a name or path from a folder leads into, and the last name of it
    private Outcome Target(Entry from, string name, out Entry folder, out string last)
    {
        var parts = Parts(name);
        (folder, last) = (from, parts is [] ? "" : parts[^1]);
        if (last is "" or "." or ".." || last.Contains('\0', StringComparison.Ordinal))
        {
            return Outcome.Invalid;
        }
        if (Walk(from, parts.AsSpan(..^1)) is not { } found || (found.Parent is null && found != Root))
        {
            return Outcome.NotFound;
        }
        folder = found;
        return found.IsFolder ? Outcome.Done : Outcome.NotAFolder;
    }

    private static Entry? Walk(Entry from, ReadOnlySpan<string> parts)
    {
        var at = from;
        foreach (var part in parts)
        {
            if (at.Children is null || !at.Children.TryGetValue(part, out var next))
            {
                return null;
            }
            at = next;
        }
        return at;
    }

    private static string[] Parts(string path) => path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
}
