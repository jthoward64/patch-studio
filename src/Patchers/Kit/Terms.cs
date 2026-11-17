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

    /// <summary>How see-through the cloth met is.</summary>
    public static CoverageTerm SeeThrough(string name, CoverageCheck check, double atLeast, double atMost) => new(new CoverageTransparency(name, check), atLeast, atMost);

    /// <summary>How far below the toes a shoe reaches, both feet.</summary>
    public static CoverageTerm[] Heels(double atLeast, double atMost, ClothFilter? cloth = null) =>
    [
        new(new CoverageDistance("under the left toes", BodyChecks.LeftToesDown, cloth), atLeast, atMost),
        new(new CoverageDistance("under the right toes", BodyChecks.RightToesDown, cloth), atLeast, atMost),
    ];
}
