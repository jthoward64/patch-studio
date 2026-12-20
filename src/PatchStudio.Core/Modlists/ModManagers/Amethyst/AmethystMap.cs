// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>Where Amethyst deploys one mod's files (<c>filegraph/adapter.py</c> <c>build_manifest</c>).</summary>
internal abstract class AmethystMap(AmethystModFiles files, AmethystBlacklist blacklist, AmethystPrefixes prefixes) : IDataPathMap
{
    public bool FollowsLinks => false;

    public bool EntersDirectory(string layerPath) => !AmethystScan.SkipsFolder(DataPath.FileName(layerPath));

    public string? ToDataPath(string layerPath) => Place([layerPath]).Select(f => f.DataPath).FirstOrDefault();

    public IEnumerable<(string LayerPath, string DataPath)> Place(IReadOnlyList<string> layerPaths) =>
        Kept(layerPaths).Select(f => (f.Path, DataPath: Destination(f.Path, f.Staged))).Where(f => f.DataPath is not null).Select(f => (f.Path, f.DataPath!));

    public IEnumerable<(string LayerPath, string GamePath)> PlaceInGame(IReadOnlyList<string> layerPaths) =>
        Kept(layerPaths).Select(f => (f.Path, GamePath: GameDestination(f.Path, f.Staged))).Where(f => f.GamePath is not null).Select(f => (f.Path, f.GamePath!));

    // the files deployed anywhere, with their paths after the folders Amethyst drops
    private IEnumerable<(string Path, string Staged)> Kept(IReadOnlyList<string> layerPaths)
    {
        List<(string Path, string Staged)> scanned =
        [
            .. layerPaths.Where(p => !AmethystScan.SkipsFile(DataPath.FileName(p)))
                .Order(LowercaseOrder.Instance)
                .Select(p => (p, prefixes.Strip(p))),
        ];
        var chosen = Chosen(scanned);
        return scanned.Where(f => !files.Excluded.Contains(f.Path) && (!chosen.TryGetValue(f.Staged, out var one) || one == f.Path) && !blacklist.Contains(f.Staged));
    }

    /// <param name="layerPath">Where the file is in the mod's folder.</param>
    /// <param name="staged">The same without the folders Amethyst drops.</param>
    protected abstract string? Destination(string layerPath, string staged);

    /// <param name="layerPath">Where the file is in the mod's folder.</param>
    /// <param name="staged">The same without the folders Amethyst drops.</param>
    /// <returns>Where it goes in the game's folder outside the data folder; null when it goes to the data folder or nowhere.</returns>
    protected abstract string? GameDestination(string layerPath, string staged);

    // the one file taken from each group at the same staged path in any case; null when none is
    private Dictionary<string, string?> Chosen(List<(string Path, string Staged)> scanned)
    {
        var first = new Dictionary<string, (string Path, string Staged)>(scanned.Count, StringComparer.OrdinalIgnoreCase);
        var groups = new Dictionary<string, List<(string Path, string Staged)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in scanned)
        {
            if (first.TryAdd(file.Staged, file))
            {
                continue;
            }
            if (!groups.TryGetValue(file.Staged, out var group))
            {
                groups[file.Staged] = group = [first[file.Staged]];
            }
            group.Add(file);
        }
        return groups.ToDictionary(g => g.Key, g => Choose(g.Value), StringComparer.OrdinalIgnoreCase);
    }

    // the first not in a dropped folder, else the one whose folders have the most capitals, else the first; of those not disabled
    private string? Choose(List<(string Path, string Staged)> group)
    {
        var kept = group.Where(f => !files.Excluded.Contains(f.Path)).ToList();
        var capitals = group.MaxBy(f => DataPath.Parent(f.Staged).Count(char.IsUpper));
        return kept.Where(f => f.Path == f.Staged).Concat(kept.Where(f => f == capitals)).Concat(kept).Select(f => f.Path).FirstOrDefault();
    }

    // as Python sorts lowercased bytes; equal paths keep the order they came in
    private sealed class LowercaseOrder : IComparer<string>
    {
        public static readonly LowercaseOrder Instance = new();

        public int Compare(string? x, string? y)
        {
            var a = x.AsSpan();
            var b = y.AsSpan();
            for (var i = 0; i < a.Length && i < b.Length; i++)
            {
                if (Lower(a[i]).CompareTo(Lower(b[i])) is var order and not 0)
                {
                    return order;
                }
            }
            return a.Length.CompareTo(b.Length);
        }

        private static char Lower(char c) => char.IsAsciiLetterUpper(c) ? (char)(c | 0x20) : c;
    }
}
