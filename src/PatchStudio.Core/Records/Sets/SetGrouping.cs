// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Sets;

/// <summary>One mod's armors grouped into sets by shared name and editor ID stems, mesh folders and meshes.</summary>
internal static class SetGrouping
{
    // a stem or mesh shared by more of a mod's armors than this says little about sets, unless the mod is small
    private const int Common = 15;
    private const int Small = 60;
    private const double Cut = 0.5;

    /// <returns>Each set's armors; every piece is in one.</returns>
    public static IReadOnlyList<IReadOnlyList<FormKey>> Group(IReadOnlyList<SetPiece> pieces)
    {
        var read = Read(pieces);
        var counts = new Counts(read);
        var related = read.Select(_ => new bool[read.Count]).ToArray();
        for (var a = 0; a < read.Count; a++)
        {
            for (var b = a + 1; b < read.Count; b++)
            {
                related[a][b] = related[b][a] = Related(read[a], read[b], counts);
            }
        }
        return
        [
            .. Components(read.Count, (a, b) => related[a][b])
                .SelectMany(c => c.Count > 2 ? Linkage(c, related) : [c])
                .Select(g => (IReadOnlyList<FormKey>)[.. g.Select(i => read[i].Piece.Key)]),
        ];
    }

    private sealed record Reading(SetPiece Piece, string[] Name, string[] EditorId, HashSet<string> Folders)
    {
        public HashSet<string> Words { get; } = [.. SetWords.Words(Piece.Name)];

        public string NameKey { get; } = string.Join(' ', Name);

        public string EditorIdKey { get; } = string.Join(' ', EditorId);
    }

    // how many of the mod's armors share each stem and mesh
    private sealed class Counts(List<Reading> read)
    {
        public int Pieces { get; } = read.Count;

        public Dictionary<string, int> Names { get; } = read.CountBy(r => r.NameKey).ToDictionary();

        public Dictionary<string, int> EditorIds { get; } = read.CountBy(r => r.EditorIdKey).ToDictionary();

        public Dictionary<string, int> Meshes { get; } = read.SelectMany(r => r.Piece.Meshes).CountBy(m => m).ToDictionary();
    }

    private static List<Reading> Read(IReadOnlyList<SetPiece> pieces)
    {
        var ordered = pieces.OrderBy(p => p.Key.ToString().ToUpperInvariant(), StringComparer.Ordinal).ToList();
        var shared = ModWords(ordered);
        return
        [
            .. ordered.Select(p => new Reading(
                p,
                [.. SetWords.Stem(p.Name, new HashSet<string>(), trailing: true)],
                [.. SetWords.Stem(p.EditorId, shared, trailing: false)],
                [.. p.Meshes.Select(Folder)])),
        ];
    }

    // editor ID words a mod puts on most of its armors, such as its prefix
    private static HashSet<string> ModWords(List<SetPiece> pieces)
    {
        if (pieces.Count < 6)
        {
            return [];
        }
        return [.. pieces.SelectMany(p => SetWords.Words(p.EditorId).Distinct()).CountBy(w => w).Where(w => w.Value >= 0.6 * pieces.Count).Select(w => w.Key)];
    }

    private static string Folder(string mesh) => mesh.AsSpan().LastIndexOf('\\') is var at and >= 0 ? mesh[..at] : "";

    private static bool Related(Reading a, Reading b, Counts counts)
    {
        if (Tiers(a, b) || Models(a, b))
        {
            return false;
        }
        if (Same(a.Name, b.Name) && (counts.Names[a.NameKey] <= Common || counts.Pieces <= Small))
        {
            return true;
        }
        if (Same(a.EditorId, b.EditorId) && (counts.EditorIds[a.EditorIdKey] <= Common || counts.Pieces <= Small))
        {
            return true;
        }
        if (a.Folders.Overlaps(b.Folders) && Math.Max(Jaccard(a.Name, b.Name), Jaccard(a.EditorId, b.EditorId)) >= 0.5)
        {
            return true;
        }
        return a.Piece.Meshes.Any(m => b.Piece.Meshes.Contains(m) && counts.Meshes[m] <= Common);
    }

    // tiers of one design, each named for a material of its own: Iron Helmet and Ebony Helmet, not Iron Armor and Banded Iron Armor
    private static bool Tiers(Reading a, Reading b) =>
        a.Piece.Materials.Count > 0 && b.Piece.Materials.Count > 0 && !a.Piece.Materials.Overlaps(b.Piece.Materials) && Named(a, b) && Named(b, a);

    // models of one maker, each named by a code of its own: T-51 and X-01 limbs, not one paint across models (Tribal T-51 and Tribal X-01)
    private static bool Models(Reading a, Reading b)
    {
        var (x, y) = (SetWords.Models(a.Piece.Name), SetWords.Models(b.Piece.Name));
        return x.Except(y).Any() && y.Except(x).Any() && !a.Words.Intersect(b.Words).Any(SetWords.Design);
    }

    private static bool Named(Reading of, Reading other) =>
        of.Piece.Materials.SelectMany(m => SetWords.Material(m) ?? []).Any(w => of.Words.Contains(w) && !other.Words.Contains(w));

    private static bool Same(string[] a, string[] b) => a.Length > 0 && a.SequenceEqual(b, StringComparer.Ordinal);

    private static double Jaccard(string[] a, string[] b)
    {
        var union = a.Union(b, StringComparer.Ordinal).Count();
        return union == 0 ? 0 : (double)a.Intersect(b, StringComparer.Ordinal).Count() / union;
    }

    /// <returns>Each connected group of the nodes 0 to count, in the order of its first node, its nodes in order.</returns>
    public static List<List<int>> Components(int count, Func<int, int, bool> edge)
    {
        var parent = Enumerable.Range(0, count).ToArray();
        int Find(int n)
        {
            while (parent[n] != n)
            {
                parent[n] = parent[parent[n]];
                n = parent[n];
            }
            return n;
        }
        for (var a = 0; a < count; a++)
        {
            for (var b = a + 1; b < count; b++)
            {
                if (edge(a, b))
                {
                    parent[Find(a)] = Find(b);
                }
            }
        }
        return [.. Enumerable.Range(0, count).GroupBy(Find).Select(g => g.ToList())];
    }

    // average linkage: two groups join while at least Cut of the pairs across them are related, the most related pair first
    private static List<List<int>> Linkage(List<int> nodes, bool[][] related)
    {
        List<List<int>> groups = [.. nodes.Select(n => new List<int> { n })];
        List<List<int>> across = [.. nodes.Select(a => nodes.Select(b => a != b && related[a][b] ? 1 : 0).ToList())];
        while (true)
        {
            var (best, keep, gone) = (-1.0, -1, -1);
            for (var i = 0; i < groups.Count; i++)
            {
                for (var j = i + 1; j < groups.Count; j++)
                {
                    var share = (double)across[i][j] / (groups[i].Count * groups[j].Count);
                    if (share >= Cut && share > best)
                    {
                        (best, keep, gone) = (share, i, j);
                    }
                }
            }
            if (keep < 0)
            {
                return groups;
            }
            groups[keep].AddRange(groups[gone]);
            groups.RemoveAt(gone);
            foreach (var row in across)
            {
                row[keep] += row[gone];
                row.RemoveAt(gone);
            }
            across.RemoveAt(gone);
            for (var k = 0; k < across.Count; k++)
            {
                across[keep][k] = k == keep ? 0 : across[k][keep];
            }
        }
    }
}
