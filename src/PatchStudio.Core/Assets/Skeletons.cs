// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;

namespace PatchStudio.Core.Assets;

/// <summary>Skeletons in a data folder, each read once.</summary>
/// <param name="open">Opens a data file; null when it is absent.</param>
/// <param name="release">The game, which names the skeletons' root bone.</param>
/// <param name="races">The skeletons the load order's races use, relative to the data folder, in load order.</param>
public sealed class Skeletons(Func<string, Stream?> open, GameRelease release, Func<IEnumerable<string>> races)
{
    private readonly ConcurrentDictionary<string, Lazy<Skeleton?>> _read = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _root = release.ToCategory() == GameCategory.Fallout4 ? "Root" : "NPC Root [Root]";
    private readonly Lazy<IReadOnlyList<string>> _races = new(() => [.. races().Distinct(StringComparer.OrdinalIgnoreCase)]);

    /// <param name="path">Relative to the data folder.</param>
    /// <returns>Null when the file is absent, does not parse, or lacks the root bone.</returns>
    public Skeleton? Get(string path) => _read.GetOrAdd(path, p => new Lazy<Skeleton?>(() =>
    {
        using var stream = open(p);
        return stream is null ? null : Untrusted.Try(() => Skeleton.Read(stream, _root));
    })).Value;

    /// <summary>The skeleton a skinned shape is placed on: the preferred one when it has every bone the shape is weighted to, else the first race's that does.</summary>
    /// <param name="bones">The shape's bones.</param>
    /// <param name="preferred">The skeleton of the race that wears the shape, relative to the data folder.</param>
    /// <param name="read">Given each skeleton file looked at; null when not wanted.</param>
    /// <returns>When no race's has every bone, the preferred skeleton, or without one, the first race's with the most of them; null when none has any.</returns>
    public Skeleton? For(IReadOnlyCollection<string> bones, string? preferred, ICollection<string>? read = null)
    {
        if (preferred is not null)
        {
            read?.Add(preferred);
        }
        var first = preferred is null ? null : Get(preferred);
        if (bones.Count == 0 || Has(first, bones))
        {
            return first;
        }
        var (best, most) = (first, 0);
        foreach (var path in Races)
        {
            read?.Add(path);
            if (Get(path) is not { } skeleton)
            {
                continue;
            }
            var has = bones.Count(b => skeleton.TryGet(b, out _));
            if (has == bones.Count)
            {
                return skeleton;
            }
            if (first is null && has > most)
            {
                (best, most) = (skeleton, has);
            }
        }
        return best;
    }

    /// <summary>The skeletons a shape the preferred one lacks bones for is tried on, in order.</summary>
    public IEnumerable<string> Races => _races.Value;

    private static bool Has(Skeleton? skeleton, IEnumerable<string> bones) => skeleton is not null && bones.All(b => skeleton.TryGet(b, out _));
}
