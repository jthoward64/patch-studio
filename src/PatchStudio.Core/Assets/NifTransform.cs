// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using NiflySharp.Structs;

namespace PatchStudio.Core.Assets;

/// <summary>A rotation, uniform scale and translation, composed as nifly's <c>MatTransform</c> composes them.</summary>
/// <param name="Rotation">The upper 3x3 holds the rotation; a vector is turned by dotting it with each row.</param>
/// <param name="Translation">Applied after rotation and scale.</param>
/// <param name="Scale">Uniform scale.</param>
public readonly record struct NifTransform(Matrix4x4 Rotation, Vector3 Translation, float Scale)
{
    public static NifTransform Identity { get; } = new(Matrix4x4.Identity, Vector3.Zero, 1);

    /// <param name="rotation">As a NIF stores it.</param>
    /// <param name="translation">As a NIF stores it.</param>
    /// <param name="scale">As a NIF stores it.</param>
    // nifly reads the file's m11, m21, m31 as its first row, the transpose of nif.xml's names
    public static NifTransform From(Matrix33 rotation, Vector3 translation, float scale) => new(
        new Matrix4x4(rotation.M11, rotation.M21, rotation.M31, 0, rotation.M12, rotation.M22, rotation.M32, 0, rotation.M13, rotation.M23, rotation.M33, 0, 0, 0, 0, 1),
        translation,
        scale);

    /// <summary>This transform after <paramref name="other"/>: applying the result is applying <paramref name="other"/>, then this.</summary>
    /// <param name="other">The transform applied first.</param>
    public NifTransform Compose(NifTransform other) =>
        new(Rotation * other.Rotation, Translation + Turn(Scale * other.Translation), Scale * other.Scale);

    public NifTransform Inverse()
    {
        Matrix4x4.Invert(Rotation, out var rotation);
        var scale = 1 / Scale;
        var inverse = new NifTransform(rotation, Vector3.Zero, scale);
        return inverse with { Translation = -scale * inverse.Turn(Translation) };
    }

    /// <param name="point">The point to move.</param>
    public Vector3 Apply(Vector3 point) => Translation + Turn(Scale * point);

    /// <summary>Rotates a vector without scaling or moving it.</summary>
    /// <param name="vector">The vector to rotate.</param>
    public Vector3 Turn(Vector3 vector) => new(
        (Rotation.M11 * vector.X) + (Rotation.M12 * vector.Y) + (Rotation.M13 * vector.Z),
        (Rotation.M21 * vector.X) + (Rotation.M22 * vector.Y) + (Rotation.M23 * vector.Z),
        (Rotation.M31 * vector.X) + (Rotation.M32 * vector.Y) + (Rotation.M33 * vector.Z));
}
