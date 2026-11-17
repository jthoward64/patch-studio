// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Joins edges into contours in pixels.</summary>
internal static class SwfEdgeChains
{
    private const float TwipsPerPixel = 20f;

    /// <summary>A fill's contours: its edges, each oriented with the fill on the same side, joined end to start.</summary>
    public static IReadOnlyList<SwfContour> Closed(IReadOnlyList<SwfEdge> edges)
    {
        var starting = new Dictionary<(int X, int Y), List<int>>();
        for (var i = 0; i < edges.Count; i++)
        {
            if (!starting.TryGetValue(edges[i].From, out var list))
            {
                starting[edges[i].From] = list = [];
            }
            list.Add(i);
        }
        var used = new bool[edges.Count];
        var contours = new List<SwfContour>();
        for (var first = 0; first < edges.Count; first++)
        {
            if (used[first])
            {
                continue;
            }
            var chain = new List<SwfEdge>();
            for (var i = (int?)first; i is { } next; i = Unused(starting, edges[next].To, used))
            {
                used[next] = true;
                chain.Add(edges[next]);
                if (edges[next].To == edges[first].From)
                {
                    break;
                }
            }
            contours.Add(Contour(chain));
        }
        return contours;
    }

    /// <summary>A stroke's contours: its edges in the order drawn, a new contour wherever one does not start where the last ended.</summary>
    public static IReadOnlyList<SwfContour> Open(IReadOnlyList<SwfEdge> edges)
    {
        var contours = new List<SwfContour>();
        var chain = new List<SwfEdge>();
        foreach (var edge in edges)
        {
            if (chain.Count > 0 && chain[^1].To != edge.From)
            {
                contours.Add(Contour(chain));
                chain = [];
            }
            chain.Add(edge);
        }
        if (chain.Count > 0)
        {
            contours.Add(Contour(chain));
        }
        return contours;
    }

    private static int? Unused(Dictionary<(int X, int Y), List<int>> starting, (int X, int Y) point, bool[] used) =>
        starting.TryGetValue(point, out var list) && list.FirstOrDefault(index => !used[index], -1) is var found and >= 0 ? found : null;

    private static SwfContour Contour(List<SwfEdge> chain) =>
        new(Pixels(chain[0].From), [.. chain.Select(e => new SwfSegment(e.Control is { } c ? Pixels(c) : null, Pixels(e.To)))]);

    private static Vector2 Pixels((int X, int Y) twips) => new(twips.X / TwipsPerPixel, twips.Y / TwipsPerPixel);
}
