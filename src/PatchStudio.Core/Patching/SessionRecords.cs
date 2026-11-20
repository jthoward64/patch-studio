// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>A session's records as Traits see them, each read once, those the project creates among them.</summary>
/// <param name="resolver">Finds the load order's records.</param>
/// <param name="modlist">Makes a record's context.</param>
/// <param name="storedTypes">Where the project file says its records were last found.</param>
/// <param name="replay">The project's Edits now, which name the records it creates.</param>
/// <remarks>Members are safe to call from any thread.</remarks>
internal sealed class SessionRecords(RecordResolver resolver, ModlistContext modlist, IReadOnlyDictionary<FormKey, string> storedTypes, Func<ReplayResult> replay)
{
    // where distribution and form-list targets usually are
    private static readonly string[] LikelyTargets = ["LeveledItem", "Container", "Outfit", "Npc", "FormList"];

    private readonly Lock _lock = new();

    // null for a record looked for and not found
    private readonly Dictionary<FormKey, IRecordContext?> _contexts = [];

    // the records the actions create, rebuilt when those actions change
    private IReadOnlyList<CreateRecord> _creates = [];
    private IReadOnlyDictionary<FormKey, ResolvedRecord> _created = new Dictionary<FormKey, ResolvedRecord>();
    private List<Problem> _createProblems = [];

    /// <summary>Every record of a type: the load order's, then those the project creates, named as the project names them.</summary>
    public RecordCatalog Catalog(RecordKind kind)
    {
        IReadOnlyList<ResolvedRecord> created;
        lock (_lock)
        {
            created = [.. _created.Values.Where(r => r.Kind == kind)];
        }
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
        lock (_lock)
        {
            // created records keep the contexts they were made with
            foreach (var summary in summaries.Where(s => s.Plugin != ProjectRecords.Plugin && _contexts.GetValueOrDefault(s.FormKey) is null))
            {
                plugins.TryAdd(summary.FormKey, summary.Plugin);
            }
        }
        var found = resolver.Records(kind, summaries.Where(s => plugins.ContainsKey(s.FormKey)).DistinctBy(s => s.FormKey));
        lock (_lock)
        {
            foreach (var (key, record) in found)
            {
                _contexts[key] = modlist.ContextOf(record, kind, plugins[key]);
            }
            return [.. summaries.Select(s => _contexts.GetValueOrDefault(s.FormKey)).OfType<IRecordContext>()];
        }
    }

    /// <summary>Every record of a type, the project's own included; none for a type the game does not list.</summary>
    public IReadOnlyList<IRecordContext> Of(string recordType) =>
        resolver.FindKind(recordType) is { } kind ? Contexts(kind, Catalog(kind).Records) : [];

    /// <summary>A record read earlier through <see cref="Contexts"/> or <see cref="Resolve"/>; null when it was not, or was not found.</summary>
    public IRecordContext? Known(FormKey record)
    {
        lock (_lock)
        {
            return _contexts.GetValueOrDefault(record);
        }
    }

    /// <summary>Every record read and found so far.</summary>
    public Dictionary<FormKey, IRecordContext> KnownRecords()
    {
        lock (_lock)
        {
            return _contexts.Where(c => c.Value is not null).ToDictionary(c => c.Key, c => c.Value!);
        }
    }

    /// <summary>Reads the records not read yet, wherever they are; one not found is remembered as such.</summary>
    public void Resolve(IEnumerable<FormKey> records)
    {
        lock (_lock)
        {
            var missing = records.Where(k => !_contexts.ContainsKey(k)).ToHashSet();
            if (missing.Count == 0)
            {
                return;
            }
            var found = resolver.Resolve(missing, resolver.Kinds.Where(k => LikelyTargets.Contains(k.Name)), storedTypes);
            foreach (var key in missing)
            {
                _contexts[key] = found.TryGetValue(key, out var record) ? modlist.ContextOf(record.Record, record.Kind, record.Plugin) : null;
            }
        }
    }

    /// <summary>Makes the records the actions create, when those differ from the ones made last.</summary>
    /// <returns>The records that could not be made, and those made again or gone since the last call.</returns>
    public (IReadOnlyList<Problem> Problems, IReadOnlyCollection<FormKey> Recreated) Create(IReadOnlyList<ProjectAction> actions)
    {
        var creates = ProjectRecords.Created(actions);
        lock (_lock)
        {
            if (creates.SequenceEqual(_creates))
            {
                return (_createProblems, []);
            }
            var recreated = _created.Keys.ToHashSet();
            foreach (var gone in recreated)
            {
                _contexts.Remove(gone);
            }
            var problems = new List<Problem>();
            _created = ProjectRecords.Build(resolver.Data.Source.Release, resolver.Kinds, creates, problems);
            foreach (var (key, record) in _created)
            {
                _contexts[key] = modlist.ContextOf(record.Record, record.Kind, record.Plugin);
                recreated.Add(key);
            }
            _creates = creates;
            _createProblems = problems;
            return (problems, recreated);
        }
    }

    /// <summary>The records the actions create, as last made.</summary>
    public IReadOnlySet<FormKey> Created
    {
        get
        {
            lock (_lock)
            {
                return _created.Keys.ToHashSet();
            }
        }
    }

    /// <summary>The type each of the records was found as; those not found, and those the project creates, whose actions give their type, are left out.</summary>
    public Dictionary<FormKey, string> TypesOf(IEnumerable<FormKey> records)
    {
        var types = new Dictionary<FormKey, string>();
        lock (_lock)
        {
            foreach (var key in records)
            {
                if (!_created.ContainsKey(key) && _contexts.GetValueOrDefault(key) is { } context)
                {
                    types.TryAdd(key, context.RecordType);
                }
            }
        }
        return types;
    }
}
