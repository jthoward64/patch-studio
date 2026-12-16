// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>A session's records as Traits see them, each read once, those the project creates among them.</summary>
/// <param name="resolver">Finds the load order's records.</param>
/// <param name="modlist">Makes a record's context.</param>
/// <param name="storedTypes">The type each record was last found as on the modlist, to look there first.</param>
/// <param name="replay">The project's Edits now, which name the records it creates.</param>
/// <remarks>Members are safe to call from any thread.</remarks>
internal sealed class SessionRecords(RecordResolver resolver, ModlistContext modlist, IReadOnlyDictionary<FormKey, string> storedTypes, Func<ReplayResult> replay)
{
    // where distribution and form-list targets usually are
    private static readonly string[] LikelyTargets = ["LeveledItem", "Container", "Outfit", "Npc", "FormList"];

    // one Create at a time; readers never take it
    private readonly Lock _creating = new();

    // null for a record looked for and not found
    private readonly ConcurrentDictionary<FormKey, IRecordContext?> _contexts = new();

    // the records the actions create as last made, replaced whole
    private volatile Made _made = new([], new Dictionary<FormKey, ResolvedRecord>(), []);

    /// <summary>Every record of a type: the load order's, then those the project creates, named as the project names them.</summary>
    public RecordCatalog Catalog(RecordKind kind)
    {
        IReadOnlyList<ResolvedRecord> created = [.. _made.Records.Values.Where(r => r.Kind == kind)];
        if (created.Count == 0)
        {
            return resolver.Catalog(kind);
        }
        var edits = replay().EditsOn;
        return resolver.Catalog(kind).With([
            .. created.Select(r => new RecordSummary(
                r.Record.FormKey, r.Record.EditorID, edits[r.Record.FormKey].Select(e => e.Edit.Change).OfType<SetName>().LastOrDefault()?.Name, [r.Plugin])),
        ]);
    }

    /// <summary>Contexts for records of one type.</summary>
    public IReadOnlyList<IRecordContext> Contexts(RecordKind kind, IEnumerable<RecordSummary> records)
    {
        var summaries = records.ToList();
        var plugins = new Dictionary<FormKey, ModKey>();
        // created records keep the contexts they were made with
        foreach (var summary in summaries.Where(s => s.Plugin != ProjectRecords.Plugin && _contexts.GetValueOrDefault(s.FormKey) is null))
        {
            plugins.TryAdd(summary.FormKey, summary.Plugin);
        }
        var found = resolver.Records(kind, summaries.Where(s => plugins.ContainsKey(s.FormKey)).DistinctBy(s => s.FormKey));
        foreach (var (key, record) in found)
        {
            // one read at the same time keeps its context; one remembered as not found is replaced
            var context = modlist.ContextOf(record, kind, plugins[key]);
            _contexts.AddOrUpdate(key, context, (_, kept) => kept ?? context);
        }
        return [.. summaries.Select(s => _contexts.GetValueOrDefault(s.FormKey)).OfType<IRecordContext>()];
    }

    /// <summary>Every record of a type, the project's own included; none for a type the game does not list.</summary>
    public IReadOnlyList<IRecordContext> Of(string recordType) =>
        resolver.FindKind(recordType) is { } kind ? Contexts(kind, Catalog(kind).Records) : [];

    /// <summary>A record read earlier through <see cref="Contexts"/> or <see cref="Resolve"/>; null when it was not, or was not found.</summary>
    public IRecordContext? Known(FormKey record) => _contexts.GetValueOrDefault(record);

    /// <summary>Every record read and found so far, and those read from now on: a live view, not a copy.</summary>
    public IReadOnlyDictionary<FormKey, IRecordContext> KnownRecords() => new KnownView(_contexts);

    /// <summary>The record, read first if it was not yet; null when it is not found.</summary>
    public IRecordContext? Resolved(FormKey record)
    {
        Resolve([record]);
        return Known(record);
    }

    /// <summary>Reads the records not read yet, wherever they are; one not found is remembered as such. Several threads may read the same record at
    /// once; the first to finish keeps it.</summary>
    public void Resolve(IEnumerable<FormKey> records)
    {
        var missing = records.Where(k => !_contexts.ContainsKey(k)).ToHashSet();
        if (missing.Count == 0)
        {
            return;
        }
        var found = resolver.Resolve(missing, resolver.Kinds.Where(k => LikelyTargets.Contains(k.Name)), storedTypes);
        foreach (var key in missing)
        {
            _contexts.TryAdd(key, found.TryGetValue(key, out var record) ? modlist.ContextOf(record.Record, record.Kind, record.Plugin) : null);
        }
    }

    /// <summary>Makes the records the actions create, when those differ from the ones made last.</summary>
    /// <returns>The records that could not be made, and those made again or gone since the last call.</returns>
    public (IReadOnlyList<Problem> Problems, IReadOnlyCollection<FormKey> Recreated) Create(IReadOnlyList<ProjectAction> actions)
    {
        var creates = ProjectRecords.Created(actions);
        lock (_creating)
        {
            var made = _made;
            if (creates.SequenceEqual(made.Creates))
            {
                return (made.Problems, []);
            }
            var recreated = made.Records.Keys.ToHashSet();
            var problems = new List<Problem>();
            var records = ProjectRecords.Build(resolver.Data.Source.Release, resolver.Kinds, creates, problems);
            foreach (var gone in recreated.Where(k => !records.ContainsKey(k)))
            {
                _contexts.TryRemove(gone, out _);
            }
            foreach (var (key, record) in records)
            {
                _contexts[key] = modlist.ContextOf(record.Record, record.Kind, record.Plugin);
                recreated.Add(key);
            }
            _made = new Made(creates, records, problems);
            return (problems, recreated);
        }
    }

    /// <summary>The records the actions create as last made, a new object whenever they are made again.</summary>
    public object CreatedVersion => _made;

    /// <summary>The records the actions create, as last made.</summary>
    public IReadOnlySet<FormKey> Created => _made.Records.Keys.ToHashSet();

    /// <summary>The type each record looked up so far was found as; those the project creates are left out.</summary>
    public Dictionary<FormKey, string> FoundTypes()
    {
        var created = _made.Records;
        return _contexts.Where(c => c.Value is not null && !created.ContainsKey(c.Key)).ToDictionary(c => c.Key, c => c.Value!.RecordType);
    }

    // the records the actions create, the actions that create them and what could not be made
    private sealed record Made(IReadOnlyList<CreateRecord> Creates, IReadOnlyDictionary<FormKey, ResolvedRecord> Records, List<Problem> Problems);

    // the records found so far, read through as they are added
    private sealed class KnownView(ConcurrentDictionary<FormKey, IRecordContext?> contexts) : IReadOnlyDictionary<FormKey, IRecordContext>
    {
        public IRecordContext this[FormKey key] => contexts.GetValueOrDefault(key) ?? throw new KeyNotFoundException(key.ToString());

        public IEnumerable<FormKey> Keys => this.Select(p => p.Key);

        public IEnumerable<IRecordContext> Values => this.Select(p => p.Value);

        public int Count => contexts.Count(c => c.Value is not null);

        public bool ContainsKey(FormKey key) => contexts.GetValueOrDefault(key) is not null;

        public bool TryGetValue(FormKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out IRecordContext value)
        {
            value = contexts.GetValueOrDefault(key);
            return value is not null;
        }

        public IEnumerator<KeyValuePair<FormKey, IRecordContext>> GetEnumerator() =>
            contexts.Where(c => c.Value is not null).Select(c => new KeyValuePair<FormKey, IRecordContext>(c.Key, c.Value!)).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
