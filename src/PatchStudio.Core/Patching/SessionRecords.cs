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

    // the load order's records; null for a record looked for and not found
    private readonly ConcurrentDictionary<FormKey, IRecordContext?> _contexts = new();

    // the records the actions create as last made, with their contexts, replaced whole
    private volatile Made _made = new([], new Dictionary<FormKey, ResolvedRecord>(), new Dictionary<FormKey, IRecordContext>(), []);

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
        var made = _made;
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
        return [.. summaries.Select(s => Known(made, s.FormKey)).OfType<IRecordContext>()];
    }

    /// <summary>Every record of a type, the project's own included; none for a type the game does not list.</summary>
    public IReadOnlyList<IRecordContext> Of(string recordType) =>
        resolver.FindKind(recordType) is { } kind ? Contexts(kind, Catalog(kind).Records) : [];

    /// <summary>A record read earlier through <see cref="Contexts"/> or <see cref="Resolve"/>; null when it was not, or was not found.</summary>
    public IRecordContext? Known(FormKey record) => Known(_made, record);

    private IRecordContext? Known(Made made, FormKey record) => made.Contexts.GetValueOrDefault(record) ?? _contexts.GetValueOrDefault(record);

    /// <summary>The records the project creates as now, then the load order's records read and found so far and those read from now on: a view, not a
    /// copy, which a record read later can join while it is read.</summary>
    public IReadOnlyDictionary<FormKey, IRecordContext> KnownRecords() => new KnownView(_made.Contexts, _contexts);

    /// <summary>As <see cref="KnownRecords"/>, copied as they stand.</summary>
    public IReadOnlyDictionary<FormKey, IRecordContext> KnownNow() => KnownRecords().ToDictionary();

    /// <summary>The load order's record of the type, the same object each time; null when the load order has none of that type.</summary>
    public IRecordContext? LoadOrder(FormKey record, RecordKind kind)
    {
        if (_contexts.GetValueOrDefault(record) is { } known)
        {
            return known.RecordType == kind.Name ? known : null;
        }
        // a record not found as this type is not remembered, as it may still be found as another
        if (resolver.ResolveAmong([record], [kind]).GetValueOrDefault(record) is not { } found)
        {
            return null;
        }
        var context = modlist.ContextOf(found.Record, found.Kind, found.Plugin);
        return _contexts.AddOrUpdate(record, context, (_, kept) => kept ?? context);
    }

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
        var made = _made;
        var missing = records.Where(k => !made.Contexts.ContainsKey(k) && !_contexts.ContainsKey(k)).ToHashSet();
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
            var problems = new List<Problem>();
            var records = ProjectRecords.Build(resolver.Data.Source.Release, resolver.Kinds, creates, problems);
            var contexts = records.ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
            _made = new Made(creates, records, contexts, problems);
            return (problems, made.Records.Keys.Union(records.Keys).ToHashSet());
        }
    }

    /// <summary>The records the actions create as last made, by FormKey, a new object whenever they are made again.</summary>
    public IReadOnlyDictionary<FormKey, IRecordContext> CreatedNow => _made.Contexts;

    /// <summary>The records the actions create, as last made.</summary>
    public IReadOnlySet<FormKey> Created => _made.Records.Keys.ToHashSet();

    /// <summary>The type each record of the load order looked up so far was found as.</summary>
    public Dictionary<FormKey, string> FoundTypes() =>
        _contexts.Where(c => c.Value is not null).ToDictionary(c => c.Key, c => c.Value!.RecordType);

    // the records the actions create, the actions that create them, their contexts and what could not be made
    private sealed record Made(
        IReadOnlyList<CreateRecord> Creates, IReadOnlyDictionary<FormKey, ResolvedRecord> Records, IReadOnlyDictionary<FormKey, IRecordContext> Contexts, List<Problem> Problems);

    // the records created, then the load order's found so far, read through as they are added
    private sealed class KnownView(IReadOnlyDictionary<FormKey, IRecordContext> made, ConcurrentDictionary<FormKey, IRecordContext?> contexts) : IReadOnlyDictionary<FormKey, IRecordContext>
    {
        public IRecordContext this[FormKey key] => TryGetValue(key, out var found) ? found : throw new KeyNotFoundException(key.ToString());

        public IEnumerable<FormKey> Keys => this.Select(p => p.Key);

        public IEnumerable<IRecordContext> Values => this.Select(p => p.Value);

        public int Count => made.Count + contexts.Count(c => c.Value is not null && !made.ContainsKey(c.Key));

        public bool ContainsKey(FormKey key) => TryGetValue(key, out _);

        public bool TryGetValue(FormKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out IRecordContext value)
        {
            value = made.GetValueOrDefault(key) ?? contexts.GetValueOrDefault(key);
            return value is not null;
        }

        public IEnumerator<KeyValuePair<FormKey, IRecordContext>> GetEnumerator() =>
            made.Concat(contexts.Where(c => c.Value is not null && !made.ContainsKey(c.Key)).Select(c => new KeyValuePair<FormKey, IRecordContext>(c.Key, c.Value!))).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
