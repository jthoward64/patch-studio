// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class NifTransformTests
{
    private static readonly NifTransform Turned = new(Matrix4x4.CreateRotationZ(0.7f) * Matrix4x4.CreateRotationX(-0.3f), new Vector3(3, -2, 5), 1.5f);
    private static readonly NifTransform Moved = new(Matrix4x4.CreateRotationY(1.1f), new Vector3(-1, 4, 0.5f), 0.8f);

    [Fact]
    public void ComposingAppliesTheOtherTransformFirst()
    {
        var point = new Vector3(1, 2, 3);
        Close(Turned.Compose(Moved).Apply(point), Turned.Apply(Moved.Apply(point)));
    }

    [Fact]
    public void TheInverseUndoesTheTransform()
    {
        var point = new Vector3(-4, 0.5f, 7);
        Close(Turned.Inverse().Apply(Turned.Apply(point)), point);
        Close(Turned.Compose(Turned.Inverse()).Apply(point), point);
    }

    [Fact]
    public void TurningIgnoresScaleAndTranslation() => Close(Turned.Turn(Vector3.UnitX), (Turned.Apply(Vector3.UnitX) - Turned.Apply(Vector3.Zero)) / Turned.Scale);

    [Fact]
    public void TheMedianTakesTheMiddleOfEachTranslationComponentAndScale()
    {
        var median = MedianTransform.Of([
            NifTransform.Identity with { Translation = new Vector3(0, 9, 2), Scale = 1 },
            NifTransform.Identity with { Translation = new Vector3(1, 0, 2), Scale = 3 },
            NifTransform.Identity with { Translation = new Vector3(10, 4, 8), Scale = 2 },
        ]);
        median.Translation.ShouldBe(new Vector3(1, 4, 2));
        median.Scale.ShouldBe(2);
    }

    [Fact]
    public void TheMedianRotationIsTheMiddleOneAboutASharedAxis()
    {
        var middle = Matrix4x4.CreateRotationZ(0.35f);
        var median = MedianTransform.Of([Rotation(Matrix4x4.CreateRotationZ(0.17f)), Rotation(middle), Rotation(Matrix4x4.CreateRotationZ(1.57f))]);
        Close(median.Turn(Vector3.UnitX), Rotation(middle).Turn(Vector3.UnitX));
        Close(median.Turn(Vector3.UnitY), Rotation(middle).Turn(Vector3.UnitY));
    }

    [Fact]
    public void TheMedianOfNothingIsTheIdentity() => MedianTransform.Of([]).ShouldBe(NifTransform.Identity);

    private static NifTransform Rotation(Matrix4x4 rotation) => NifTransform.Identity with { Rotation = rotation };

    private static void Close(Vector3 actual, Vector3 expected) => Vector3.Distance(actual, expected).ShouldBeLessThan(1e-4f, $"{actual} is not {expected}");
}
