// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>How far down a run of checks cloth reaches without a gap: where the last covered step from the top sits.</summary>
/// <param name="Name">How a reason names it, such as "left leg".</param>
/// <param name="Steps">The checks from the top down, each with where it sits from 0 to 1.</param>
/// <param name="Covered">The least share of a step's rays cloth must block for it to count as covered.</param>
/// <param name="Cloth">Which cloth counts; opaque cloth at any distance when null.</param>
/// <param name="Bare">Whether to measure how far down it stays bare instead, as an opening such as a neckline reaches.</param>
/// <param name="Lead">How many steps at the top may hold the other way before the run starts, as a collar above a keyhole does.</param>
/// <remarks>0 when not even the first step past the lead is covered, or bare.</remarks>
public sealed record CoverageHem(string Name, IReadOnlyList<(double At, MeshShapeCheck Check)> Steps, double Covered, ClothFilter? Cloth = null, bool Bare = false, int Lead = 0) : MeshShapeMeasure(Name)
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [.. Steps.Select(s => s.Check)];

    public override double? Value(MeshShapeReadings readings)
    {
        var shares = Steps.Select(s => (s.At, Share: readings.Share(Cloth ?? ClothFilter.Opaque, s.Check))).ToList();
        if (shares.Any(s => s.Share is null))
        {
            return null;
        }
        var lead = shares.Take(Lead).TakeWhile(s => (s.Share >= Covered) == Bare).Count();
        return shares.Skip(lead).TakeWhile(s => (s.Share >= Covered) != Bare).Select(s => s.At).LastOrDefault();
    }

    public override string Describe(double? value) => Bare ? Strings.FormatCoverageDownBare(Name, Percent(value)) : Strings.FormatCoverageDownCovered(Name, Percent(value));
}
