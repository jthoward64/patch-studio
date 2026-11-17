// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Contract.Coverage;

/// <summary>What of the body an armor covers, found by casting rays from the bones of the skeleton it is worn on.</summary>
public interface ICoverage
{
    /// <summary>Runs checks against every mesh the armor puts on a wearer of that sex, together.</summary>
    /// <param name="record">An armor.</param>
    /// <param name="sex">Whose meshes.</param>
    /// <param name="checks">The checks.</param>
    /// <returns>One result for each check, in order; null when the record has no mesh for that sex.</returns>
    IReadOnlyList<CoverageResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks);

    /// <summary>How far a heels framework raises a wearer of that sex, as the armor's meshes record it for one.</summary>
    /// <param name="record">An armor.</param>
    /// <param name="sex">Whose meshes.</param>
    /// <returns>Null when no framework raises any of them.</returns>
    float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => null;
}
