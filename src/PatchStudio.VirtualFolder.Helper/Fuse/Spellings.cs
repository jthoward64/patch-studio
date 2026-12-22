// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.VirtualFolder.Helper.Fuse;

/// <summary>The spellings the kernel may hold each name under since it was last told that every name changed. It follows a change made under one
/// spelling itself; only that notice reaches the others.</summary>
internal sealed class Spellings
{
    private static readonly Spelling Several = new(0, "");

    private ConcurrentDictionary<(long Folder, string Name), Spelling> _told = New();
    private long _changes;

    /// <summary>How many changes were made, to tell whether one came while a listing was read.</summary>
    public long Changes => Volatile.Read(ref _changes);

    /// <summary>Notes that the kernel may hold the name in the folder it knows by that number; before the answer is looked for.</summary>
    public void Told(Entry folder, ulong node, string name)
    {
        var spelling = new Spelling(node, name);
        Volatile.Read(ref _told).AddOrUpdate((folder.Id, name), spelling, (_, had) => had == spelling ? had : Several);
    }

    /// <summary>Counts a change made to the name under this spelling, and says whether the kernel may hold it under another.</summary>
    public bool Changed(Entry folder, ulong node, string name)
    {
        Interlocked.Increment(ref _changes);
        return Volatile.Read(ref _told).TryGetValue((folder.Id, name), out var had) && had != new Spelling(node, name);
    }

    /// <summary>Forgets every spelling; before the kernel is told, so one noted after is kept.</summary>
    public void Forget() => Interlocked.Exchange(ref _told, New());

    private static ConcurrentDictionary<(long Folder, string Name), Spelling> New() => new(AnyCase.Instance);

    private readonly record struct Spelling(ulong Node, string Name);

    private sealed class AnyCase : IEqualityComparer<(long Folder, string Name)>
    {
        public static readonly AnyCase Instance = new();

        public bool Equals((long Folder, string Name) x, (long Folder, string Name) y) =>
            x.Folder == y.Folder && string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((long Folder, string Name) obj) => HashCode.Combine(obj.Folder, StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name));
    }
}
