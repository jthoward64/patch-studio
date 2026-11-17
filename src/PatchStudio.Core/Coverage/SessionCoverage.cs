// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>Coverage for a project's records, each record, wearer and set of checks cast once.</summary>
/// <param name="session">The project.</param>
public sealed class SessionCoverage(ProjectSession session) : ICoverage
{
    private readonly ConcurrentDictionary<(FormKey, MaleFemaleGender, string), Lazy<IReadOnlyList<CoverageResult>?>> _results = [];
    private readonly HeelHeights _heels = new(session);

    public IReadOnlyList<CoverageResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks)
    {
        // checks are records, whose text names every value, so equal checks give equal keys
        var key = (record.FormKey, sex, string.Join("\n", checks));
        return _results.GetOrAdd(key, _ => new Lazy<IReadOnlyList<CoverageResult>?>(() =>
        {
            var files = ModelAssets.Files(session, record).Where(f => f.Sex == sex).ToList();
            return files.Count == 0 ? null : CoverageAssets.Check(session, files, [.. ModelAssets.Naked(session, record).Where(f => f.Sex == sex)], checks);
        })).Value;
    }

    public float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => _heels.Of(ModelAssets.Files(session, record).Where(f => f.Sex == sex));

    /// <summary>Every result cast so far for a record and wearer, whichever checks asked.</summary>
    /// <param name="record">The record.</param>
    /// <param name="sex">Whose meshes.</param>
    public IReadOnlyList<CoverageResult> Results(FormKey record, MaleFemaleGender sex) =>
        [.. _results.Where(r => r.Key.Item1 == record && r.Key.Item2 == sex && r.Value.IsValueCreated).SelectMany(r => r.Value.Value ?? [])];
}
