// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.VirtualFolder.Helper.Fuse;

/// <summary>The numbers the kernel knows entries by. A file has one, however its name is cased. A folder has one for each spelling of its path, since
/// the kernel allows a folder one name at a time and would move it from one spelling to the other. Another mount has others: Wine tells files apart by
/// their number alone.</summary>
internal sealed class Nodes
{
    public const ulong Root = 1;

    // above any file's, which is its entry's
    private const ulong FirstFolder = 1UL << 62;

    private readonly ConcurrentDictionary<ulong, Entry> _entries = new();
    private readonly ConcurrentDictionary<(ulong Folder, string Name), ulong> _folders = new();
    private readonly ulong _mount = (ulong)System.Security.Cryptography.RandomNumberGenerator.GetInt32(1, 1 << 21) << 40;
    private ulong _lastFolder;

    public Nodes(Entry root)
    {
        _lastFolder = FirstFolder + _mount;
        _entries[Root] = root;
    }

    public Entry? this[ulong node] => _entries.GetValueOrDefault(node);

    /// <param name="folder">The folder's number the entry was asked for in.</param>
    /// <param name="name">The name it was asked for by.</param>
    /// <param name="entry">The entry.</param>
    public ulong Of(ulong folder, string name, Entry entry)
    {
        if (!entry.IsFolder)
        {
            var file = _mount + (ulong)entry.Id;
            _entries.TryAdd(file, entry);
            return file;
        }
        return _folders.AddOrUpdate((folder, name), _ => Add(entry), (_, had) => _entries[had] == entry ? had : Add(entry));
    }

    /// <summary>A folder the kernel moves keeps the number it knows it by.</summary>
    public void Moved(ulong from, string name, ulong to, string newName)
    {
        if (_folders.TryRemove((from, name), out var node))
        {
            _folders[(to, newName)] = node;
        }
    }

    private ulong Add(Entry entry)
    {
        var node = Interlocked.Increment(ref _lastFolder);
        _entries[node] = entry;
        return node;
    }
}
