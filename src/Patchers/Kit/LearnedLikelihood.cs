// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>How likely a <see cref="MeshShapeModel"/> rates one of its keywords; the recipe gives the value, as it reads no checks of its own.</summary>
/// <param name="Head">The model's keyword.</param>
public sealed record LearnedLikelihood(string Head) : MeshShapeMeasure("")
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [];

    public override double? Value(MeshShapeReadings readings) => null;

    public override string Describe(double? value) => Strings.FormatMeshShapeLearned(Percent(value));
}
