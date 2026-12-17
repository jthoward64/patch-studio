// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>The folders Amethyst drops from the start of a mod's paths (<c>filegraph/adapter.py</c> <c>_strip</c>).</summary>
/// <param name="everyMod">Folders dropped whatever the mod.</param>
/// <param name="ownMod">The mod's own, as names or paths.</param>
internal sealed class AmethystPrefixes(IEnumerable<string> everyMod, IReadOnlyCollection<string> ownMod)
{
    private readonly HashSet<string> _folders =
        everyMod.Concat(ownMod.Where(p => !p.Contains('/', StringComparison.Ordinal))).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private readonly string[] _paths = [.. ownMod.Where(p => p.Contains('/', StringComparison.Ordinal)).OrderByDescending(p => p.Length)];

    public string Strip(string layerPath)
    {
        var path = Array.Find(_paths, p => DataPath.IsUnder(layerPath, p, nested: true)) is { } prefix ? layerPath[(prefix.Length + 1)..] : layerPath;
        var dropped = _folders.GetAlternateLookup<ReadOnlySpan<char>>();
        for (var slash = path.IndexOf('/', StringComparison.Ordinal); slash > 0 && dropped.Contains(path.AsSpan(0, slash)); slash = path.IndexOf('/', StringComparison.Ordinal))
        {
            path = path[(slash + 1)..];
        }
        return path;
    }
}
