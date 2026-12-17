// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>Mesh shape rays as thin prisms to draw with the armor: up to the cloth each met and a little past it, or their full length when open.</summary>
public static class MeshShapeRayMesh
{
    private const float Radius = 0.12f;

    // how far a ray is drawn past the cloth it met: enough to see where it came through
    private const float Beyond = 5;

    // how far an open ray is drawn, shorter than it is cast
    private const float Open = 8;

    /// <summary>One part for each kind of ray present, and for the stretches past the cloth they met.</summary>
    /// <param name="hits">The rays and what they met.</param>
    public static IReadOnlyList<RayPart> Of(IEnumerable<RayHit> hits) =>
    [
        .. hits.SelectMany(Segments).GroupBy(s => (s.Kind, s.Beyond)).Select(g =>
            new RayPart(Prisms($"{g.Key.Kind}{(g.Key.Beyond ? " beyond" : "")}", g.Select(s => (s.From, s.To))), g.Key.Kind, g.Key.Beyond)),
    ];

    private static IEnumerable<(RayKind Kind, bool Beyond, Vector3 From, Vector3 To)> Segments(RayHit hit)
    {
        var (start, direction, kind) = (hit.Ray.Origin, hit.Ray.Direction, Kind(hit));
        if (hit.Drawn is not { } distance)
        {
            return [(kind, false, start, start + (direction * MathF.Min(Open, hit.Ray.MaxDistance)))];
        }
        var met = start + (direction * distance);
        return [(kind, false, start, met), (kind, true, met, met + (direction * MathF.Min(Beyond, hit.Ray.MaxDistance - distance)))];
    }

    private static RayKind Kind(RayHit hit) => hit.Sheer is not null || hit.Alpha is { Opaque: false } ? RayKind.SeeThrough : hit.Blocked ? RayKind.Blocked : RayKind.Open;

    private static MeshPart Prisms(string name, IEnumerable<(Vector3 From, Vector3 To)> segments)
    {
        var (positions, normals, indices) = (new List<float>(), new List<float>(), new List<uint>());
        foreach (var (start, end) in segments)
        {
            var direction = Vector3.Normalize(end - start);
            var across = Vector3.Normalize(Vector3.Cross(direction, MathF.Abs(direction.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX));
            var other = Vector3.Cross(direction, across);
            var first = (uint)(positions.Count / 3);
            for (var corner = 0; corner < 3; corner++)
            {
                var angle = corner * 2 * MathF.PI / 3;
                var outward = (MathF.Cos(angle) * across) + (MathF.Sin(angle) * other);
                foreach (var at in new[] { start, end })
                {
                    var p = at + (outward * Radius);
                    positions.AddRange([p.X, p.Y, p.Z]);
                    normals.AddRange([outward.X, outward.Y, outward.Z]);
                }
            }
            for (uint side = 0; side < 3; side++)
            {
                var (a, b) = (first + (side * 2), first + ((side + 1) % 3 * 2));
                indices.AddRange([a, a + 1, b + 1, a, b + 1, b]);
            }
        }
        return new MeshPart(name, positions.ToArray(), normals.ToArray(), Array.Empty<float>(), indices.ToArray(), new NifShape(name, [], null));
    }
}
