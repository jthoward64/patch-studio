// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>The parts of the body a keyword's section can belong to, as <see cref="Contract.TraitInfo.Region"/> names them, worded alike in every patcher.</summary>
public static class BodyRegions
{
    public static string WholeBody => Strings.RegionWholeBody;

    public static string Top => Strings.RegionTop;

    public static string Bottom => Strings.RegionBottom;

    public static string LegsAndFeet => Strings.RegionLegsAndFeet;

    public static string Accessories => Strings.RegionAccessories;

    public static string Other => Strings.RegionOther;
}
