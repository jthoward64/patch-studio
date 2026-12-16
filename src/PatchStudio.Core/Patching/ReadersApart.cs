// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>The record types whose Edits from the frameworks below a point may differ from the live ones although their own Edits do not: a framework
/// reading across records reads one whose Edits below differ, and what it reads can change records of the type.</summary>
/// <param name="frameworks">The frameworks.</param>
/// <param name="below">The layers below the point.</param>
/// <param name="isType">Whether a record may be of a type.</param>
internal sealed class ReadersApart(SessionFrameworks frameworks, LayersBelow below, Func<FormKey, string, bool> isType)
{
    private readonly ConcurrentDictionary<string, bool> _apart = new(StringComparer.Ordinal);

    // the types read of the records whose Edits below differ, worked out once, or again after a failure
    private Lazy<HashSet<string>>? _differing;

    /// <summary>Whether the frameworks may give records of the type other Edits below the point than live.</summary>
    public bool Of(string recordType) => _apart.GetOrAdd(recordType, type => Differing() is { Count: > 0 } differing && frameworks.LayersRead(type, differing.Contains));

    private HashSet<string> Differing()
    {
        var differing = Volatile.Read(ref _differing) ?? Interlocked.CompareExchange(ref _differing, new(Find), null) ?? _differing;
        try
        {
            return differing.Value;
        }
        catch
        {
            Interlocked.CompareExchange(ref _differing, null, differing);
            throw;
        }
    }

    private HashSet<string> Find()
    {
        HashSet<string> read = [.. frameworks.Runtime.Layers.SelectMany(l => l.Info.Reads ?? Enumerable.Empty<string>())];
        return read.Count == 0 ? [] : [.. below.Differing.SelectMany(k => read.Where(t => isType(k, t)))];
    }
}
