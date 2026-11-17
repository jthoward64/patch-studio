// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets;

/// <summary>The median of several transforms, as nifly's <c>CalcMedianMatTransform</c> takes it.</summary>
public static class MedianTransform
{
    /// <param name="transforms">The transforms; the identity when there are none.</param>
    public static NifTransform Of(IReadOnlyList<NifTransform> transforms) => transforms.Count == 0
        ? NifTransform.Identity
        : new NifTransform(
            Rotation([.. transforms.Select(t => t.Rotation)]),
            Median([.. transforms.Select(t => t.Translation)]),
            Median([.. transforms.Select(t => t.Scale)]));

    // median of rotation vectors, rebased on their approximate mean
    private static Matrix4x4 Rotation(IReadOnlyList<Matrix4x4> rotations)
    {
        var mean = rotations.Aggregate(Vector3.Zero, (sum, r) => sum + ToVector(r)) / rotations.Count;
        var origin = ToMatrix(mean);
        var back = Matrix4x4.Transpose(origin);
        return origin * ToMatrix(Median([.. rotations.Select(r => ToVector(back * r))]));
    }

    private static Vector3 Median(IReadOnlyList<Vector3> values) =>
        new(Median([.. values.Select(v => v.X)]), Median([.. values.Select(v => v.Y)]), Median([.. values.Select(v => v.Z)]));

    private static float Median(float[] values)
    {
        Array.Sort(values);
        var half = values.Length / 2;
        return values.Length % 2 == 1 ? values[half] : (values[half] + values[half - 1]) / 2;
    }

    private static Matrix4x4 ToMatrix(Vector3 v)
    {
        double angle = v.Length();
        var cos = Math.Cos(angle);
        var sin = Math.Sin(angle);
        var oneMinusCos = cos > .5 ? sin * sin / (1 + cos) : 1 - cos;
        var n = angle != 0 ? v / (float)angle : Vector3.UnitX;
        var c = (float)oneMinusCos;
        var (k, s) = ((float)cos, (float)sin);
        return new Matrix4x4(
            (n.X * n.X * c) + k, (n.X * n.Y * c) + (n.Z * s), (n.Z * n.X * c) - (n.Y * s), 0,
            (n.X * n.Y * c) - (n.Z * s), (n.Y * n.Y * c) + k, (n.Y * n.Z * c) + (n.X * s), 0,
            (n.Z * n.X * c) + (n.Y * s), (n.Y * n.Z * c) - (n.X * s), (n.Z * n.Z * c) + k, 0,
            0, 0, 0, 1);
    }

    private static Vector3 ToVector(Matrix4x4 m)
    {
        var cos = (m.M11 + m.M22 + m.M33 - 1) * 0.5;
        var axis = new Vector3(m.M23 - m.M32, m.M31 - m.M13, m.M12 - m.M21);
        if (cos > 0.5)
        {
            double sin2 = axis.Length();
            return sin2 == 0 ? Vector3.Zero : axis * (float)(Math.Asin(sin2 * 0.5) / sin2);
        }
        if (cos > -1)
        {
            return Vector3.Normalize(axis) * (float)Math.Acos(cos);
        }
        var v = Vector3.Normalize(new Vector3(
            (float)Math.Sqrt(Math.Max(0, (m.M11 - cos) * 0.5)),
            (float)Math.Sqrt(Math.Max(0, (m.M22 - cos) * 0.5)),
            (float)Math.Sqrt(Math.Max(0, (m.M33 - cos) * 0.5))));
        return new Vector3(m.M23 < m.M32 ? -v.X : v.X, m.M31 < m.M13 ? -v.Y : v.Y, m.M12 < m.M21 ? -v.Z : v.Z) * MathF.PI;
    }
}
