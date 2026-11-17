// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;

namespace PatchStudio.Core.Assets;

/// <summary>Skeletons in a data folder, each read once.</summary>
/// <param name="open">Opens a data file; null when it is absent.</param>
/// <param name="release">The game, which names the skeletons' root bone.</param>
public sealed class Skeletons(Func<string, Stream?> open, GameRelease release)
{
    private readonly ConcurrentDictionary<string, Lazy<Skeleton?>> _read = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _root = release.ToCategory() == GameCategory.Fallout4 ? "Root" : "NPC Root [Root]";

    /// <param name="path">Relative to the data folder.</param>
    /// <returns>Null when the file is absent, does not parse, or lacks the root bone.</returns>
    public Skeleton? Get(string path) => _read.GetOrAdd(path, p => new Lazy<Skeleton?>(() =>
    {
        using var stream = open(p);
        return stream is null ? null : Untrusted.Try(() => Skeleton.Read(stream, _root), out _);
    })).Value;
}
