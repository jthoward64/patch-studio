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

    /// <summary>Values worked out from checks' results, which the host may keep with every file the meshes' cast reads, so asking again need not cast while those files are as they were.</summary>
    /// <param name="record">An armor.</param>
    /// <param name="sex">Whose meshes.</param>
    /// <param name="checks">The checks the values are worked out from.</param>
    /// <param name="measures">
    /// What each value is, one for each: records, lists, tuples, enums and primitives naming it whole, so equal measures of the
    /// same meshes have equal values. One holding anything else, such as a delegate, is worked out every time.
    /// </param>
    /// <param name="values">
    /// Works out one value for each measure, in order, from the checks' results, in the order of <paramref name="checks"/>; it may
    /// read <see cref="HeelHeight"/> for the same record and sex, and nothing else.
    /// </param>
    /// <returns>Null when the record has no mesh for that sex.</returns>
    IReadOnlyList<double?>? Measure(
        IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks, IReadOnlyList<object> measures,
        Func<IReadOnlyList<CoverageResult>, IReadOnlyList<double?>> values) =>
        Check(record, sex, checks) is { } results ? values(results) : null;

    /// <summary>How far a heels framework raises a wearer of that sex, as the armor's meshes record it for one.</summary>
    /// <param name="record">An armor.</param>
    /// <param name="sex">Whose meshes.</param>
    /// <returns>Null when no framework raises any of them.</returns>
    float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => null;

    /// <summary>
    /// Meshes the armor's checks and measures since the project last changed could not read: an attachment left out, or a mesh
    /// without which nothing was measured.
    /// </summary>
    /// <param name="record">An armor.</param>
    IReadOnlyList<Problem> Problems(IRecordContext record) => [];
}
