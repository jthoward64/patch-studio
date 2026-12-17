// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Models;

/// <summary>A shape drawn at any weight, between its two ends as the game blends them.</summary>
/// <param name="High">At the highest weight.</param>
/// <param name="Low">At the lowest; null when it is the same at every weight.</param>
internal sealed record WeightedPart(RenderPart High, RenderPart? Low)
{
    /// <returns>A mesh's shapes with those of its other end, which are the same ones in the same order.</returns>
    public static IEnumerable<WeightedPart> Of(IReadOnlyList<RenderPart> high, IReadOnlyList<RenderPart> low) =>
        high.Select((part, i) => new WeightedPart(part, i < low.Count && low[i].Part.Positions.Length == part.Part.Positions.Length ? low[i] : null));

    /// <param name="weight">From 0 to 100.</param>
    public RenderPart At(int weight)
    {
        if (Low is null || weight >= 100)
        {
            return High;
        }
        if (weight <= 0)
        {
            return Low;
        }
        var (high, low) = (High.Part, Low.Part);
        return High with
        {
            Part = high with
            {
                Positions = Blend(high.Positions, low.Positions, weight),
                Normals = Blend(high.Normals, low.Normals, weight),
                Uvs = Blend(high.Uvs, low.Uvs, weight),
            },
        };
    }

    private static ReadOnlyMemory<float> Blend(ReadOnlyMemory<float> high, ReadOnlyMemory<float> low, int weight)
    {
        if (high.Length != low.Length)
        {
            return high;
        }
        var to = high.Span;
        var from = low.Span;
        var blended = new float[to.Length];
        for (var i = 0; i < blended.Length; i++)
        {
            blended[i] = float.Lerp(from[i], to[i], weight / 100f);
        }
        return blended;
    }
}
