// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>Coverage for a project's records, each set of meshes, wearer and set of checks cast once while it stays cached.</summary>
/// <remarks>
/// Records whose meshes are the same, as colour variants often are, share one cast; each naked body is read once. Casts are let go
/// by size, oldest first, and cast again when asked for again.
/// </remarks>
/// <param name="session">The project.</param>
/// <param name="generation">The bytes of casts each of the cache's two generations holds.</param>
/// <param name="bodies">The naked bodies each of their two generations holds.</param>
public sealed class SessionCoverage(ProjectSession session, long generation = SessionCoverage.Generation, int bodies = SessionCoverage.Bodies) : ICoverage
{
    private const long Generation = 256L << 20;

    private const int Bodies = 16;
    private const long AskedGeneration = 16L << 20;

    // a result's bytes besides its hits, and an asked key's besides its text
    private const int EntryBytes = 64;

    private readonly ByteGenerations<string, Lazy<IReadOnlyList<CoverageResult>?>> _results = new(generation, StringComparer.Ordinal);
    // counted, not sized: a body grows as its checks' rays are kept
    private readonly ByteGenerations<string, Lazy<NakedBody>> _bodies = new(bodies, StringComparer.Ordinal);
    // the checks asked for each record and wearer since the project's Edits last changed, by the key their cast is cached under
    private readonly ByteGenerations<(FormKey, MaleFemaleGender, long), ConcurrentDictionary<string, IReadOnlyList<CoverageCheck>>> _asked = new(AskedGeneration);
    private readonly HeelHeights _heels = new(session);
    private readonly TextureAlphas _textures = new(session);

    public IReadOnlyList<CoverageResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks)
    {
        List<ModelFile> files = [.. ModelAssets.Files(session, record).Where(f => f.Sex == sex)];
        if (files.Count == 0 || !ModelAssets.WornByPeople(session, record))
        {
            return null;
        }
        List<ModelFile> naked = [.. ModelAssets.Naked(session, record).Where(f => f.Sex == sex)];
        var bodyKey = ModelFile.Key(naked);
        // checks are records, whose text names every value, so equal checks give equal keys
        var key = string.Join("\n", [ModelFile.Key(files), bodyKey, .. checks.Select(c => c.ToString())]);
        var askedKey = (record.FormKey, sex, session.EditVersion);
        if (!_asked.TryGet(askedKey, out var asked))
        {
            asked = _asked.GetOrAdd(askedKey, new(StringComparer.Ordinal));
        }
        if (asked.TryAdd(key, checks))
        {
            _asked.Charge((key.Length * sizeof(char)) + EntryBytes);
        }
        if (_results.TryGet(key, out var cached))
        {
            return cached.Value;
        }
        var made = new Lazy<IReadOnlyList<CoverageResult>?>(() =>
            CoverageAssets.Check(session, files, Body(bodyKey, naked), _textures, checks));
        var kept = _results.GetOrAdd(key, made);
        if (ReferenceEquals(kept, made))
        {
            _results.Charge(Size(made.Value));
        }
        return kept.Value;
    }

    private NakedBody Body(string key, IReadOnlyList<ModelFile> naked)
    {
        if (_bodies.TryGet(key, out var kept))
        {
            return kept.Value;
        }
        var made = new Lazy<NakedBody>(() => NakedBody.Of(session, naked));
        kept = _bodies.GetOrAdd(key, made);
        if (ReferenceEquals(kept, made))
        {
            _bodies.Charge(1);
        }
        return kept.Value;
    }

    public float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => _heels.Of(ModelAssets.Files(session, record).Where(f => f.Sex == sex));

    /// <summary>Every result for a record and wearer, whichever checks asked since the project's Edits last changed, cast again where let go.</summary>
    /// <param name="record">The record.</param>
    /// <param name="sex">Whose meshes.</param>
    public IReadOnlyList<CoverageResult> Results(IRecordContext record, MaleFemaleGender sex) =>
        _asked.TryGet((record.FormKey, sex, session.EditVersion), out var asked) ? [.. asked.Values.ToList().SelectMany(checks => Check(record, sex, checks) ?? [])] : [];

    // its hits, and an entry for each result and the list
    private static long Size(IReadOnlyList<CoverageResult>? results) =>
        results is null ? EntryBytes : (results.Sum(r => (long)(r.Hits?.Count ?? 0)) * Unsafe.SizeOf<RayHit>()) + ((results.Count + 1L) * EntryBytes);
}
