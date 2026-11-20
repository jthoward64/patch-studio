// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>Shorthands for the terms coverage rules are written in.</summary>
public static class Terms
{
    /// <summary>At least this share of the check's rays meet cloth.</summary>
    public static CoverageTerm Covered(string name, CoverageCheck check, double atLeast, ClothFilter? cloth = null) => new(new CoverageShare(name, check, cloth), AtLeast: atLeast);

    /// <summary>At most this share of the check's rays meet cloth.</summary>
    public static CoverageTerm Open(string name, CoverageCheck check, double atMost, ClothFilter? cloth = null) => new(new CoverageShare(name, check, cloth), AtMost: atMost);

    /// <summary>A measure in a range.</summary>
    public static CoverageTerm Within(CoverageMeasure measure, double atLeast, double atMost) => new(measure, atLeast, atMost);

    /// <summary>Cloth this close to the skin, or further.</summary>
    public static CoverageTerm OffSkin(string name, CoverageCheck check, double atLeast, double atMost) => new(new CoverageGap(name, check), atLeast, atMost);

    /// <summary>
    /// Covered less than the bound, never at it: where two garments meet at a bound, one takes it and the other
    /// <see cref="Covered"/> everything from it.
    /// </summary>
    public static CoverageTerm Under(string name, CoverageCheck check, double bound, ClothFilter? cloth = null) => new(new CoverageShare(name, check, cloth), AtMost: Math.BitDecrement(bound));

    /// <summary>A measure less than the bound, never at it.</summary>
    public static CoverageTerm Under(CoverageMeasure measure, double bound) => new(measure, AtMost: Math.BitDecrement(bound));

    /// <summary>How much of the cloth met is modelled solid rather than as a single sheet.</summary>
    public static CoverageTerm Solid(string name, CoverageCheck check, double atLeast) => new(new CoverageSolid(name, check), AtLeast: atLeast);

    /// <summary>How see-through the cloth met is.</summary>
    public static CoverageTerm SeeThrough(string name, CoverageCheck check, double atLeast, double atMost) => new(new CoverageTransparency(name, check), atLeast, atMost);

    /// <summary>How high a shoe's heel is by its shape, both feet, whatever framework raises it.</summary>
    public static CoverageTerm[] HeelsByShape(double atLeast, double atMost) =>
    [
        new(new HeelHeight(Regions.LeftHeel, BodyChecks.LeftUnderFoot), atLeast, atMost),
        new(new HeelHeight(Regions.RightHeel, BodyChecks.RightUnderFoot), atLeast, atMost),
    ];

    /// <summary>Shoes not measured flat: each heel at least that high, or not measured at all.</summary>
    public static CoverageTerm[] HeelsNotFlat(double atLeast) => [.. HeelsByShape(atLeast, double.PositiveInfinity).Select(t => t with { HoldsUnknown = true })];

    /// <summary>How far a heels framework raises the wearer.</summary>
    public static CoverageTerm HeelsByFramework(double atLeast, double atMost) => new(new FrameworkHeel(Regions.HeelsFrameworkHeight), atLeast, atMost);

    /// <summary>No heels framework raising the wearer: an empty range, so only an unknown height holds.</summary>
    public static CoverageTerm NoFrameworkHeel() => HeelsByFramework(double.PositiveInfinity, double.NegativeInfinity) with { HoldsUnknown = true };
}
