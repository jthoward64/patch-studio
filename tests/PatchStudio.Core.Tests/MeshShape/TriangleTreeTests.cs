// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class TriangleTreeTests
{
    [Fact]
    public void ARayMeetsTheSameNearestTriangleAsTestingEveryOne()
    {
        // a fixed sequence, so a failure repeats
        var state = 7u;
        float Next()
        {
            state = (state * 1664525) + 1013904223;
            return ((state >> 8) / (float)(1 << 24) * 40) - 20;
        }
        var positions = Enumerable.Range(0, 600 * 3).SelectMany(_ => new[] { Next(), Next(), Next() }).ToArray();
        var indices = Enumerable.Range(0, 600 * 3).Select(i => (uint)i).ToArray();
        var caster = new MeshShapeCaster([new MeshPart("Soup", positions, Array.Empty<float>(), Array.Empty<float>(), indices, new NifShape("Soup", [], null, null, false))], _ => null);

        for (var r = 0; r < 200; r++)
        {
            var origin = new Vector3(Next(), Next(), Next());
            var direction = Vector3.Normalize(new Vector3(Next(), Next(), Next()));
            var everyOne = Enumerable.Range(0, 600).Select(t => Distance(positions, t, origin, direction)).Where(d => d is not null).Min();
            var nearest = caster.Cast(new MeshShapeRay(origin, direction, 0, 100)).Distance;

            if (everyOne is { } e && e <= 100)
            {
                nearest.ShouldNotBeNull();
                nearest.Value.ShouldBe(e, 1e-4f);
            }
            else
            {
                nearest.ShouldBeNull();
            }
        }
    }

    [Fact]
    public void ARayMeetsTheSameNearestTriangleOnAGridOfEqualCentres()
    {
        // rows of identical triangles stacked in place, so most splits fall among equal keys
        var positions = Enumerable.Range(0, 40 * 40 * 3).SelectMany(i =>
        {
            var (cell, corner) = (i / 3 / 3, i % 3);
            var (x, z) = (cell % 40, cell / 40 % 13);
            return new[] { x + (corner == 1 ? 1f : 0), 0f, z + (corner == 2 ? 1f : 0) };
        }).ToArray();
        var indices = Enumerable.Range(0, 40 * 40 * 3).Select(i => (uint)i).ToArray();
        var caster = new MeshShapeCaster([new MeshPart("Grid", positions, Array.Empty<float>(), Array.Empty<float>(), indices, new NifShape("Grid", [], null, null, false))], _ => null);

        for (var x = 0.25f; x < 40; x += 1.5f)
        {
            var origin = new Vector3(x, -5, 0.25f);
            var everyOne = Enumerable.Range(0, 1600).Select(t => Distance(positions, t, origin, Vector3.UnitY)).Where(d => d is not null).Min();

            caster.Cast(new MeshShapeRay(origin, Vector3.UnitY, 0, 100)).Distance.ShouldBe(everyOne);
        }
    }

    // Möller-Trumbore, both faces
    private static float? Distance(float[] positions, int triangle, Vector3 origin, Vector3 direction)
    {
        Vector3 At(int i) => new(positions[i * 3], positions[(i * 3) + 1], positions[(i * 3) + 2]);
        var (a, b, c) = (At(triangle * 3), At((triangle * 3) + 1), At((triangle * 3) + 2));
        var (ab, ac) = (b - a, c - a);
        var p = Vector3.Cross(direction, ac);
        var det = Vector3.Dot(ab, p);
        if (MathF.Abs(det) < 1e-9f)
        {
            return null;
        }
        var s = (origin - a) / det;
        var u = Vector3.Dot(s, p);
        var q = Vector3.Cross(s, ab);
        var v = Vector3.Dot(direction, q);
        var t = Vector3.Dot(ac, q);
        return u >= 0 && v >= 0 && u + v <= 1 && t >= 0 ? t : null;
    }
}
