// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>
/// The body an armor is measured on: the wearer's naked body, or the armor's own skin where its torso is shaped clearly
/// otherwise, as a body morphed bigger under cloth built for it is.
/// </summary>
public static class OwnBody
{
    /// <summary>How far, in game units, most of an armor's torso skin lies from the naked body's for it to be its own.</summary>
    public const float Apart = 3;

    // the share of the torso skin's vertices whose distance is read
    private const double Most = 0.95;

    // of each part the naked shapes it replaces cover, the share of their area its own skin must cover
    private const double Replaces = 0.5;

    private static readonly HashSet<BodyPart> Torso = [BodyPart.Chest, BodyPart.Breast, BodyPart.Belly, BodyPart.Pelvis, BodyPart.Groin, BodyPart.Butt];

    /// <summary>The body to measure an armor on.</summary>
    /// <param name="naked">The wearer's naked body.</param>
    /// <param name="parts">The armor's shapes, placed.</param>
    public static NakedBody For(NakedBody naked, IReadOnlyList<MeshPart> parts)
    {
        List<MeshPart> own = [.. parts.Where(p => p.Shape.Skin && p.Shape.Drawn)];
        if (own.Count == 0 || !(Distance(own, naked.Skin) > Apart))
        {
            return naked;
        }
        List<MeshPart> replaced = [.. naked.Parts.Where(p => p.Shape.Skin && Areas(p).Keys.Any(Torso.Contains))];
        var ownAreas = Sum(own.Select(Areas));
        if (Sum(replaced.Select(Areas)).Any(a => ownAreas.GetValueOrDefault(a.Key) < a.Value * Replaces))
        {
            return naked;
        }
        return new NakedBody([.. own, .. naked.Parts.Except(replaced)]) { Inputs = naked.Inputs };
    }

    /// <summary>How far most of the skin's torso vertices lie from the nearest of the body's; null when it has no torso.</summary>
    /// <param name="skin">An armor's skin shapes, placed.</param>
    /// <param name="body">The naked body's skin shapes, placed.</param>
    public static float? Distance(IReadOnlyList<MeshPart> skin, IReadOnlyList<MeshPart> body)
    {
        var grid = new Grid(body.SelectMany(Vertices).Select(v => v.Point));
        List<float> distances = [.. skin.SelectMany(Vertices).Where(v => v.Part is { } p && Torso.Contains(p)).Select(v => grid.Nearest(v.Point))];
        if (distances.Count == 0)
        {
            return null;
        }
        distances.Sort();
        return distances[Math.Min(distances.Count - 1, (int)(Most * distances.Count))];
    }

    private static IEnumerable<(Vector3 Point, BodyPart? Part)> Vertices(MeshPart part)
    {
        var positions = part.Positions.ToArray();
        var bones = part.VertexBones.ToArray();
        for (var i = 0; (i * 3) + 2 < positions.Length; i++)
        {
            yield return (new Vector3(positions[i * 3], positions[(i * 3) + 1], positions[(i * 3) + 2]), i < bones.Length ? SkinSamples.PartOf(part.Bones[bones[i]]) : null);
        }
    }

    // each part's skin area, a triangle counted to the part of its first corner's bone
    private static Dictionary<BodyPart, double> Areas(MeshPart part)
    {
        var positions = part.Positions.Span;
        var indices = part.Indices.Span;
        var bones = part.VertexBones.Span;
        Dictionary<BodyPart, double> areas = [];
        for (var t = 0; t + 2 < indices.Length; t += 3)
        {
            if (indices[t] >= bones.Length || SkinSamples.PartOf(part.Bones[bones[(int)indices[t]]]) is not { } bodyPart)
            {
                continue;
            }
            var (a, b, c) = (At(positions, indices[t]), At(positions, indices[t + 1]), At(positions, indices[t + 2]));
            areas[bodyPart] = areas.GetValueOrDefault(bodyPart) + (Vector3.Cross(b - a, c - a).Length() / 2);
        }
        return areas;
    }

    private static Vector3 At(ReadOnlySpan<float> positions, uint i) => new(positions[(int)i * 3], positions[((int)i * 3) + 1], positions[((int)i * 3) + 2]);

    private static Dictionary<BodyPart, double> Sum(IEnumerable<Dictionary<BodyPart, double>> areas) =>
        areas.SelectMany(a => a).GroupBy(a => a.Key).ToDictionary(g => g.Key, g => g.Sum(a => a.Value));

    // points bucketed in cubes Apart wide, so a point's neighbours within Apart lie in the cubes round its own
    private sealed class Grid
    {
        private readonly Dictionary<(int, int, int), List<Vector3>> _cells = [];

        public Grid(IEnumerable<Vector3> points)
        {
            foreach (var point in points)
            {
                var key = Cell(point);
                if (!_cells.TryGetValue(key, out var cell))
                {
                    _cells[key] = cell = [];
                }
                cell.Add(point);
            }
        }

        // the distance to the nearest point, or past Apart when none is within it
        public float Nearest(Vector3 point)
        {
            var (x, y, z) = Cell(point);
            var nearest = float.PositiveInfinity;
            for (var i = x - 1; i <= x + 1; i++)
            {
                for (var j = y - 1; j <= y + 1; j++)
                {
                    for (var k = z - 1; k <= z + 1; k++)
                    {
                        if (_cells.TryGetValue((i, j, k), out var cell))
                        {
                            foreach (var other in cell)
                            {
                                nearest = MathF.Min(nearest, Vector3.Distance(point, other));
                            }
                        }
                    }
                }
            }
            return nearest;
        }

        private static (int, int, int) Cell(Vector3 point) => ((int)MathF.Floor(point.X / Apart), (int)MathF.Floor(point.Y / Apart), (int)MathF.Floor(point.Z / Apart));
    }
}
