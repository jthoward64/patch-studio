// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Noggog;

namespace PatchStudio.Previsibine;

/// <summary>A reference's rotation as the game applies it.</summary>
internal static class Rotations
{
    /// <summary>R in world = position + scale * R * local: X(rx) * Y(ry) * Z(rz) in DirectXMath's layout, on column vectors.</summary>
    public static double[][] Of(P3Float rotation)
    {
        var (sx, cx) = Math.SinCos(rotation.X);
        var (sy, cy) = Math.SinCos(rotation.Y);
        var (sz, cz) = Math.SinCos(rotation.Z);
        double[][] x = [[1, 0, 0], [0, cx, sx], [0, -sx, cx]];
        double[][] y = [[cy, 0, -sy], [0, 1, 0], [sy, 0, cy]];
        double[][] z = [[cz, sz, 0], [-sz, cz, 0], [0, 0, 1]];
        return Multiply(x, Multiply(y, z));
    }

    private static double[][] Multiply(double[][] a, double[][] b)
    {
        double[][] m = [new double[3], new double[3], new double[3]];
        for (var i = 0; i < 3; i++)
        {
            for (var j = 0; j < 3; j++)
            {
                m[i][j] = (a[i][0] * b[0][j]) + (a[i][1] * b[1][j]) + (a[i][2] * b[2][j]);
            }
        }
        return m;
    }
}
