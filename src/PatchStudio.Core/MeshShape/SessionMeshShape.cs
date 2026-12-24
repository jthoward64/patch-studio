// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.MeshShape;

/// <summary>Mesh shape for a project's records, each set of meshes, wearer and set of checks cast once while it stays cached.</summary>
/// <remarks>
/// Records whose meshes are the same, as colour variants often are, share one cast; each naked body is read once. Casts are let go
/// by size, oldest first, and cast again when asked for again.
/// </remarks>
/// <param name="session">The project.</param>
/// <param name="generation">The bytes of casts each of the cache's two generations holds.</param>
/// <param name="bodies">The naked bodies each of their two generations holds.</param>
/// <param name="values">The file measured values are kept in between sessions; null keeps them only in memory.</param>
public sealed class SessionMeshShape(ProjectSession session, long generation = SessionMeshShape.Generation, int bodies = SessionMeshShape.Bodies, string? values = null) : IMeshShape
{
    private const long Generation = 256L << 20;

    private const int Bodies = 16;
    private const long AskedGeneration = 16L << 20;

    // a result's bytes besides its hits, and an asked key's besides its text
    private const int EntryBytes = 64;

    // a measure's name, or null for one that cannot be named whole
    private static readonly ConditionalWeakTable<object, string?> MeasureKeys = [];

    // a list of checks' key, by the list; a list asked for again is keyed once
    private static readonly ConditionalWeakTable<IReadOnlyList<MeshShapeCheck>, string> ChecksKeys = [];

    private readonly ByteGenerations<string, Lazy<Cast>> _results = new(generation, StringComparer.Ordinal);
    // counted, not sized: a body grows as its checks' rays are kept
    private readonly ByteGenerations<string, Lazy<NakedBody>> _bodies = new(bodies, StringComparer.Ordinal);
    // the checks asked for each record and wearer at the latest version of the project's Edits any were asked at
    private readonly ByteGenerations<(FormKey, MaleFemaleGender), Asked> _asked = new(AskedGeneration);
    // the meshes each cast left out or failed on, by the key it is cached under; only casts with some
    private readonly ConcurrentDictionary<string, IReadOnlyList<Problem>> _problems = new(StringComparer.Ordinal);
    private readonly HeelHeights _heels = new(session);
    private readonly TextureAlphas _textures = new(session);
    private readonly MeshShapeValues _values = new(
        session.Modlist.Data, values, () => $"{string.Join("\n", session.Skeletons.Races)}\n\n{new HeelHeights(session).JsonText()}", TimeSpan.FromSeconds(15));

    public IReadOnlyList<MeshShapeResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<MeshShapeCheck> checks) =>
        Wearer(record, sex, checks) is { } wearer ? CastFor(Ask(record, sex, wearer, checks), wearer, checks).Results : null;

    public IReadOnlyList<double?>? Measure(
        IRecordContext record, MaleFemaleGender sex, IReadOnlyList<MeshShapeCheck> checks, IReadOnlyList<object> measures,
        Func<IReadOnlyList<MeshShapeResult>, IReadOnlyList<double?>> values)
    {
        if (Wearer(record, sex, checks) is not { } wearer)
        {
            return null;
        }
        var key = Ask(record, sex, wearer, checks);
        List<string?> named = [.. measures.Select(m => MeasureKeys.GetValue(m, Named))];
        var keys = named.Contains(null) ? null : named.OfType<string>().ToList();
        if (keys is not null && _values.Get(wearer.Meshes, keys) is { } kept)
        {
            return kept;
        }
        var cast = CastFor(key, wearer, checks);
        var made = values(cast.Results);
        // values missing a mesh are not kept, so a later session casts again and reports it again
        if (keys is not null && cast.Skipped.Count == 0)
        {
            _values.Put(wearer.Meshes, cast.Inputs.Concat(HeelHeights.Inputs(wearer.Files)), keys, made);
        }
        return made;
    }

    /// <summary>Forgets every measured value, in memory and in the file it is kept in.</summary>
    public void ClearValues() => _values.Clear();

    /// <summary>Writes the measured values to their file now rather than shortly after the last was added.</summary>
    public void SaveValues() => _values.Save();

    /// <inheritdoc cref="MeshShapeValues.SaveAdded"/>
    public void SaveAddedValues() => _values.SaveAdded();

    /// <inheritdoc cref="MeshShapeValues.Retire"/>
    public void Retire() => _values.Retire();

    // checks are records, whose text names every value, so equal checks give equal keys
    private static string ChecksKey(IReadOnlyList<MeshShapeCheck> checks)
    {
        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        foreach (var check in checks)
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(check.ToString()));
            hash.AppendData("\n"u8);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static string? Named(object measure)
    {
        try
        {
            return CanonicalKey.Of(measure);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    // a record's meshes for one wearer and that wearer's naked body; null when it has none or is not worn by people
    private Worn? Wearer(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<MeshShapeCheck> checks)
    {
        List<ModelFile> files = [.. ModelAssets.Worn(session, record).Where(f => f.Sex == sex)];
        if (files.Count == 0 || !ModelAssets.WornByPeople(session, record))
        {
            return null;
        }
        List<ModelFile> naked = [.. ModelAssets.Naked(session, record).Where(f => f.Sex == sex)];
        List<ModelFile>? seen = checks.Any(c => c.Origin is SeenSkin) ? [.. ModelAssets.Body(session, record).Where(f => f.Sex == sex)] : null;
        var meshes = $"{ModelFile.Key(files)}\n{ModelFile.Key(naked)}";
        return new Worn(files, naked, ModelFile.Key(naked), seen, seen is null ? meshes : $"{meshes}\n{ModelFile.Key(seen)}");
    }

    // the key the checks' cast is cached under, kept as asked for the record and wearer
    private string Ask(IRecordContext record, MaleFemaleGender sex, Worn wearer, IReadOnlyList<MeshShapeCheck> checks)
    {
        var key = $"{wearer.Meshes}\n{ChecksKeys.GetValue(checks, ChecksKey)}";
        var (at, version) = ((record.FormKey, sex), session.EditVersion);
        if (!_asked.TryGet(at, out var asked) || asked.Version < version)
        {
            if (asked is not null)
            {
                _asked.Remove(at, asked);
            }
            asked = _asked.GetOrAdd(at, new Asked(version, Edits(record.FormKey), new(StringComparer.Ordinal)));
        }
        // a later version's checks are not joined by those of an earlier one
        if (asked.Version <= version && asked.Checks.TryAdd(key, checks))
        {
            _asked.Charge((key.Length * sizeof(char)) + EntryBytes);
        }
        return key;
    }

    private Cast CastFor(string key, Worn wearer, IReadOnlyList<MeshShapeCheck> checks)
    {
        if (_results.TryGet(key, out var cached))
        {
            return Made(_results, key, cached);
        }
        var made = new Lazy<Cast>(() =>
        {
            var read = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var skipped = new List<Problem>();
            try
            {
                var cast = new Cast(MeshShapeAssets.Check(session, wearer.Files, Body(wearer.Body, wearer.Naked), wearer.Seen is { } seen ? Body(ModelFile.Key(seen), seen) : null, _textures, checks, read, skipped), read, skipped);
                if (skipped.Count > 0)
                {
                    _problems[key] = skipped;
                }
                return cast;
            }
            catch (ProblemException e) when (e.Problem is UnreadableFile)
            {
                _problems[key] = [e.Problem];
                throw;
            }
        });
        var kept = _results.GetOrAdd(key, made);
        if (ReferenceEquals(kept, made))
        {
            _results.Charge(Size(Made(_results, key, made)));
        }
        return Made(_results, key, kept);
    }

    // a mesh that does not parse stays failed; any other failure, as of a file held by another program, is let go to be tried again
    private static T Made<T>(ByteGenerations<string, Lazy<T>> cache, string key, Lazy<T> kept)
    {
        try
        {
            return kept.Value;
        }
        catch (Exception e) when (e is not ProblemException)
        {
            cache.Remove(key, kept);
            throw;
        }
    }

    private NakedBody Body(string key, IReadOnlyList<ModelFile> naked)
    {
        if (_bodies.TryGet(key, out var kept))
        {
            return Made(_bodies, key, kept);
        }
        var made = new Lazy<NakedBody>(() => NakedBody.Of(session, naked));
        kept = _bodies.GetOrAdd(key, made);
        if (ReferenceEquals(kept, made))
        {
            _bodies.Charge(1);
        }
        return Made(_bodies, key, kept);
    }

    /// <summary>Builds the naked bodies of the game's default player race, which most armors are measured over, and their skin's samples, ahead of the first armor.</summary>
    public void Prepare()
    {
        var naked = ModelAssets.PlayerNaked(session);
        foreach (var sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male })
        {
            List<ModelFile> files = [.. naked.Where(f => f.Sex == sex)];
            if (files.Count > 0)
            {
                _ = Body(ModelFile.Key(files), files).Samples;
            }
        }
    }

    public float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => _heels.Of(ModelAssets.Worn(session, record).Where(f => f.Sex == sex));

    /// <summary>Every result for a record and wearer, whichever checks asked since the project's Edits last changed, cast again where let go.</summary>
    /// <param name="record">The record.</param>
    /// <param name="sex">Whose meshes.</param>
    public IReadOnlyList<MeshShapeResult> Results(IRecordContext record, MaleFemaleGender sex) =>
        _asked.TryGet((record.FormKey, sex), out var asked) && asked.Version == session.EditVersion ? [.. asked.Checks.Values.ToList().SelectMany(checks => Check(record, sex, checks) ?? [])] : [];

    /// <remarks>Only while the project's Edits on the record are those the checks were asked with.</remarks>
    public IReadOnlyList<Problem> Problems(IRecordContext record) =>
    [
        .. new[] { MaleFemaleGender.Male, MaleFemaleGender.Female }
            .SelectMany(sex => _asked.TryGet((record.FormKey, sex), out var asked) && asked.Edits.SequenceEqual(Edits(record.FormKey)) ? asked.Checks.Keys.ToList() : [])
            .SelectMany(key => _problems.GetValueOrDefault(key) ?? [])
            .Distinct(),
    ];

    // its hits, and an entry for each result, input and the list
    private static long Size(Cast cast) =>
        (cast.Results.Sum(r => (long)(r.Hits?.Count ?? 0)) * Unsafe.SizeOf<RayHit>()) + ((cast.Results.Count + cast.Inputs.Count + 1L) * EntryBytes);

    private List<Contract.Edits.Edit> Edits(FormKey record) => [.. session.Replay.AllOn[record].Select(e => e.Edit)];

    /// <param name="Version">The version of the project's Edits they were asked at.</param>
    /// <param name="Edits">The project's Edits on the record then.</param>
    /// <param name="Checks">The checks, by the key their cast is cached under.</param>
    private sealed record Asked(long Version, IReadOnlyList<Contract.Edits.Edit> Edits, ConcurrentDictionary<string, IReadOnlyList<MeshShapeCheck>> Checks);

    /// <param name="Files">The meshes worn.</param>
    /// <param name="Naked">The wearer's naked body.</param>
    /// <param name="Body">The body's key.</param>
    /// <param name="Seen">What of that body is drawn while the meshes are worn; null when no check asks.</param>
    /// <param name="Meshes">The meshes' and bodies' key.</param>
    private sealed record Worn(IReadOnlyList<ModelFile> Files, IReadOnlyList<ModelFile> Naked, string Body, IReadOnlyList<ModelFile>? Seen, string Meshes);

    /// <param name="Results">One result for each check.</param>
    /// <param name="Inputs">Every data file the results can depend on.</param>
    /// <param name="Skipped">The attachments left out for not parsing.</param>
    private sealed record Cast(IReadOnlyList<MeshShapeResult> Results, IReadOnlyCollection<string> Inputs, IReadOnlyList<Problem> Skipped);
}
