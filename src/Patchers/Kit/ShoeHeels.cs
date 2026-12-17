// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using static PatchStudio.Patchers.Kit.Terms;

namespace PatchStudio.Patchers.Kit;

/// <summary>How high a shoe's heel is: as a heels framework records it where one does, by the shoe's shape where none does.</summary>
public static class ShoeHeels
{
    /// <summary>The ways a heel falls in the range, each with its terms and the other reading given beside it, so a mismatch shows.</summary>
    /// <param name="from">The lowest heel, in game units.</param>
    /// <param name="to">The highest heel, in game units.</param>
    /// <param name="flat">How high each heel's shape must be for a framework's height to count, a shoe below it being flat.</param>
    public static IReadOnlyList<(MeshShapeTerm[] Terms, MeshShapeTerm[] Reported)> Between(double from, double to, double flat) =>
    [
        ([HeelsByFramework(from, to), .. HeelsNotFlat(flat)], HeelsByShape(from, to)),
        ([.. HeelsByShape(from, to), NoFrameworkHeel()], [HeelsByFramework(from, to)]),
    ];
}
