// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kid;

/// <summary>The positions still to try for a record, lowest first: those tried on every record, shared, and those the record made worth trying.</summary>
/// <param name="scanned">The positions tried on every record, ascending; read, not copied.</param>
internal sealed class KidCandidates(int[] scanned)
{
    private int _next;

    /// <summary>The positions the record made worth trying.</summary>
    public SortedSet<int> Added { get; } = [];

    public bool Any => _next < scanned.Length || Added.Count > 0;

    /// <summary>Takes the lowest position left; there must be one.</summary>
    public int Take()
    {
        var (fromScanned, fromAdded) = (_next < scanned.Length ? scanned[_next] : int.MaxValue, Added.Count > 0 ? Added.Min : int.MaxValue);
        if (fromAdded <= fromScanned)
        {
            Added.Remove(fromAdded);
        }
        if (fromScanned <= fromAdded)
        {
            _next++;
        }
        return Math.Min(fromScanned, fromAdded);
    }
}
