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

/// <summary>Coverage for a project's records, each set of meshes, wearer and set of checks cast once.</summary>
/// <remarks>Records whose meshes are the same, as colour variants often are, share one cast; each naked body is read once.</remarks>
/// <param name="session">The project.</param>
public sealed class SessionCoverage(ProjectSession session) : ICoverage
{
    private readonly ConcurrentDictionary<string, Lazy<IReadOnlyList<CoverageResult>?>> _results = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Lazy<NakedBody>> _bodies = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<(FormKey, MaleFemaleGender), ConcurrentDictionary<string, byte>> _asked = [];
    private readonly HeelHeights _heels = new(session);
    private readonly TextureAlphas _textures = new(session);

    public IReadOnlyList<CoverageResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks)
    {
        List<ModelFile> files = [.. ModelAssets.Files(session, record).Where(f => f.Sex == sex)];
        if (files.Count == 0)
        {
            return null;
        }
        List<ModelFile> naked = [.. ModelAssets.Naked(session, record).Where(f => f.Sex == sex)];
        var bodyKey = Key(naked);
        // checks are records, whose text names every value, so equal checks give equal keys
        var key = string.Join("\n", [Key(files), bodyKey, .. checks.Select(c => c.ToString())]);
        _asked.GetOrAdd((record.FormKey, sex), _ => new(StringComparer.Ordinal)).TryAdd(key, 0);
        return _results.GetOrAdd(key, _ => new Lazy<IReadOnlyList<CoverageResult>?>(() =>
            CoverageAssets.Check(session, files, _bodies.GetOrAdd(bodyKey, _ => new Lazy<NakedBody>(() => NakedBody.Of(session, naked))).Value, _textures, checks))).Value;
    }

    public float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => _heels.Of(ModelAssets.Files(session, record).Where(f => f.Sex == sex));

    /// <summary>Every result cast so far for a record and wearer, whichever checks asked.</summary>
    /// <param name="record">The record.</param>
    /// <param name="sex">Whose meshes.</param>
    public IReadOnlyList<CoverageResult> Results(FormKey record, MaleFemaleGender sex) =>
        _asked.TryGetValue((record, sex), out var keys)
            ? [.. keys.Keys.Select(k => _results[k]).Where(r => r.IsValueCreated).SelectMany(r => r.Value ?? [])]
            : [];

    // what of a set of meshes a cast reads: the files, the skeleton each is placed on, and what is drawn with them
    private static string Key(IEnumerable<ModelFile> files) =>
        string.Join("|", files.Select(f => $"{f.Path}>{f.Skeleton}>{f.Sex}>{string.Join(",", f.Attachments)}"));
}
