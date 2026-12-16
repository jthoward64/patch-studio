// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.ExceptionServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's replay kept between changes: a change runs again only the records the steps it adds or takes out reach.</summary>
/// <remarks>A record's outcome depends only on the record and the steps that may apply to it, so the others' outcomes are kept as they are.</remarks>
/// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
/// <param name="modlist">Resolves the keywords the project's rules name; null when no rule filters on more than forms and record types.</param>
/// <param name="ofType">The records of a type, for a rule limited to types rather than forms; null when no rule needs it.</param>
/// <param name="typeOf">The type of a record an Edit targets, found if need be; <paramref name="records"/>' when null.</param>
internal sealed class ReplayEngine(
    Func<FormKey, IRecordContext?> records, IModlistContext? modlist, Func<string, IEnumerable<IRecordContext>>? ofType, Func<FormKey, string?>? typeOf = null)
{
    // records replayed between progress reports
    private const int ReportEvery = 64;

    private readonly Func<Contract.Rules.Rule, CompiledRule> _compile = CompiledRule.Cache(modlist);
    private readonly TypeRecords _types = new(ofType);
    // the records of each type as each replay listed them
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ReplayResult, TypeRecords.Listing> _listings = [];
    // the records each step applied to
    private readonly Dictionary<ReplayStep, HashSet<FormKey>> _reached = [];
    private PatcherSessions? _sessions;
    private StepIndex? _index;
    private ReplayState _state = ReplayState.None;
    private LayerMasks _masks = LayerMasks.None;

    /// <summary>Brings the replay to the actions; with patchers other than the last ones, every record is replayed.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    /// <param name="sessions">The installed patchers, opened for the modlist.</param>
    /// <param name="recreated">The records the project creates that were made again or are gone since the last change.</param>
    /// <param name="progress">Told the share of records replayed.</param>
    /// <param name="masks">What each layer leaves out; nothing when null.</param>
    public ReplayResult Apply(
        IReadOnlyList<ProjectAction> actions, PatcherSessions sessions, IReadOnlyCollection<FormKey> recreated, IProgress<double>? progress = null, LayerMasks? masks = null)
    {
        masks ??= LayerMasks.None;
        var masked = masks.ChangedFrom(_masks).ToList();
        _masks = masks;
        if (!ReferenceEquals(sessions, _sessions))
        {
            (_sessions, _index, _state) = (sessions, null, ReplayState.None);
            _reached.Clear();
        }
        if (recreated.Count > 0)
        {
            _types.Forget();
        }
        var types = _types.Current;
        var fresh = _index is null;
        var index = _index ??= new StepIndex(_compile, records, _types.Typed);
        var (removed, steps, foundAgain, flagsBefore) = index.Update(actions, recreated);
        // a step indexed again in the same place is neither taken out nor added
        var added = steps.Except(removed).ToHashSet();

        // records a taken out step applied to, records named by steps added or found otherwise than before, and records the project made again
        var affected = new HashSet<FormKey>(recreated);
        foreach (var step in removed.Except(steps))
        {
            if (_reached.Remove(step, out var reached))
            {
                affected.UnionWith(reached);
            }
        }
        foreach (var step in added.Where(s => s.Forms is not null))
        {
            affected.UnionWith(step.Forms!.Where(f => index.NamedRecord(f) is not null));
        }
        affected.UnionWith(foundAgain);
        affected.UnionWith(masked.Where(f => Context(index, types, f) is not null));

        // a record of a type that steps were added for changes only from the first added step that matches it
        var addedOf = index.Types.ToDictionary(t => t, t => index.OfType(t).Where(p => added.Contains(index.Steps[p])).ToList(), StringComparer.Ordinal);
        var probed = addedOf.Where(a => a.Value.Count > 0).SelectMany(a => types.Of(a.Key).Keys).Where(k => !affected.Contains(k)).ToHashSet();

        // a record's outcome depends only on it and the steps, so records are replayed side by side once every type is listed
        List<FormKey> keys = [.. probed, .. affected];
        if (keys.Count > 0)
        {
            foreach (var type in index.Types)
            {
                types.Of(type);
            }
        }
        var found = new (bool Changed, RecordOutcome? Outcome)[keys.Count];
        var done = 0;
        Replayed(() => Parallel.For(0, keys.Count, i =>
        {
            if (Interlocked.Increment(ref done) is var replayed && replayed % ReportEvery == 1)
            {
                progress?.Report((double)(replayed - 1) / keys.Count);
            }
            found[i] = i < probed.Count ? Probed(keys[i]) : (true, Context(index, types, keys[i]) is { } record ? Run(index, types, record, sessions) : null);
        }));
        var changes = new Dictionary<FormKey, RecordOutcome?>();
        for (var i = 0; i < keys.Count; i++)
        {
            if (found[i].Changed)
            {
                changes[keys[i]] = found[i].Outcome;
            }
        }
        if (recreated.Count > 0)
        {
            Reorder(changes, types);
        }

        foreach (var (key, outcome) in changes)
        {
            foreach (var step in _state.Outcomes.GetValueOrDefault(key)?.Applied ?? [])
            {
                _reached.GetValueOrDefault(step)?.Remove(key);
            }
            foreach (var step in outcome?.Applied ?? [])
            {
                if (!_reached.TryGetValue(step, out var reached))
                {
                    _reached[step] = reached = [];
                }
                reached.Add(key);
            }
        }
        (_state, var touched) = _state.With(changes, index.Positions, TypeOf);
        var flagged = flagsBefore.Keys.Union(index.Flags.Keys).Where(k => flagsBefore.GetValueOrDefault(k) != index.Flags.GetValueOrDefault(k));
        var result = new ReplayResult(_state, index.Rules, Problems(index, _state), index.Flags, fresh ? null : touched.Union(flagged).ToHashSet(), index.Positions);
        _listings.AddOrUpdate(result, types);
        return result;

        (bool Changed, RecordOutcome? Outcome) Probed(FormKey key)
        {
            var listed = ListedUnder(index, types, key).ToList();
            var (record, _) = types.Of(listed[0])[key];
            var positions = listed.Aggregate((IEnumerable<int>)[], (merged, type) => StepIndex.Merge(merged, addedOf[type]));
            return Probe(index, types, record, sessions, positions, listed, added);
        }

    }

    /// <summary>Keeps nothing of the replays so far, so the next replays every record from nothing; for after a change that failed partway.</summary>
    public void Forget()
    {
        (_index, _state, _masks) = (null, ReplayState.None, LayerMasks.None);
        _reached.Clear();
        _types.Forget();
    }

    /// <summary>What the actions would do to some records, leaving the replay as it is; of the steps' own problems, only those of steps naming them.</summary>
    /// <param name="actions">Actions not yet recorded, oldest first, with no gestures.</param>
    /// <param name="sessions">The installed patchers, opened for the modlist.</param>
    /// <param name="only">The records to replay.</param>
    /// <param name="masks">What each layer leaves out.</param>
    /// <param name="of">The replay whose records the actions are tried on, records of a type listed as they were for it; the latest when null.</param>
    public ReplayResult Trial(IReadOnlyList<ProjectAction> actions, PatcherSessions sessions, IReadOnlySet<FormKey> only, LayerMasks masks, ReplayResult? of = null)
    {
        var types = of is not null && _listings.TryGetValue(of, out var listing) ? listing : _types.Current;
        var index = new StepIndex(_compile, records, _types.Typed, only);
        index.Update(actions, []);
        var (state, _) = ReplayState.None.With(
            only.ToDictionary(k => k, k => Context(index, types, k) is { } record ? Run(index, types, record, sessions, masks) : null), index.Positions, TypeOf);
        return new ReplayResult(state, index.Rules, Problems(index, state), index.Flags, null, index.Positions);
    }

    private string? TypeOf(FormKey form) => typeOf is null ? records(form)?.RecordType : typeOf(form);

    // a record that fails fails the change as it would replayed alone, not wrapped with the others' failures
    private static void Replayed(Action replay)
    {
        try
        {
            replay();
        }
        catch (AggregateException e)
        {
            ExceptionDispatchInfo.Throw(e.InnerExceptions[0]);
        }
    }

    // walks the steps that applied before and those added, until an added one matches; from there every step that may apply runs
    private (bool Changed, RecordOutcome? Outcome) Probe(
        StepIndex index, TypeRecords.Listing types, IRecordContext record, PatcherSessions sessions, IEnumerable<int> positions, IReadOnlyList<string> listed, HashSet<ReplayStep> added)
    {
        var replay = new RecordReplay(record, sessions, modlist!, _masks);
        var applied = _state.Outcomes.GetValueOrDefault(record.FormKey)?.Applied.Select(index.PositionOf) ?? [];
        foreach (var position in StepIndex.Merge(applied, positions))
        {
            var step = index.Steps[position];
            if (!added.Contains(step))
            {
                replay.Run(step, position);
            }
            else if (replay.Matches(step))
            {
                return (true, From(index, types, replay, record.FormKey, listed, position));
            }
        }
        return (false, null);
    }

    // every step that may apply from a position on, where the record changes first
    private static RecordOutcome? From(StepIndex index, TypeRecords.Listing types, RecordReplay replay, FormKey record, IReadOnlyList<string> listed, int first)
    {
        foreach (var next in index.StepsFor(record, listed).Where(p => p >= first))
        {
            replay.Run(index.Steps[next], next);
        }
        return replay.Outcome(s => Order(types, s, record));
    }

    // a kept record found by type sits where its types now list it, each type's records counted before the next type's
    private void Reorder(Dictionary<FormKey, RecordOutcome?> changes, TypeRecords.Listing types)
    {
        foreach (var (key, kept) in _state.Outcomes)
        {
            if (kept.Applied[0].Types is not null && !changes.ContainsKey(key) && Order(types, kept.Applied[0], key) is var order && order != kept.Order)
            {
                changes[key] = kept with { Order = order };
            }
        }
    }

    private RecordOutcome? Run(StepIndex index, TypeRecords.Listing types, IRecordContext record, PatcherSessions sessions, LayerMasks? masks = null)
    {
        var replay = new RecordReplay(record, sessions, modlist!, masks ?? _masks);
        foreach (var position in index.StepsFor(record.FormKey, ListedUnder(index, types, record.FormKey)))
        {
            replay.Run(index.Steps[position], position);
        }
        return replay.Outcome(s => Order(types, s, record.FormKey));
    }

    // the record as the steps name it, else as its type lists it
    private static IRecordContext? Context(StepIndex index, TypeRecords.Listing types, FormKey key) =>
        index.NamedRecord(key) ?? index.Types.Select(t => types.Of(t).GetValueOrDefault(key).Record).FirstOrDefault(r => r is not null);

    private static IEnumerable<string> ListedUnder(StepIndex index, TypeRecords.Listing types, FormKey key) => index.Types.Where(t => types.Of(t).ContainsKey(key));

    private static RecordOrder Order(TypeRecords.Listing types, ReplayStep step, FormKey key)
    {
        if (step.Forms is not null)
        {
            return new RecordOrder(step, step.PlaceOf(key));
        }
        var offset = 0;
        foreach (var type in step.Types!)
        {
            var listed = types.Of(type);
            if (listed.TryGetValue(key, out var found))
            {
                return new RecordOrder(step, offset + found.Index);
            }
            offset += listed.Count;
        }
        throw new InvalidOperationException($"{key} is neither named by nor of a type of the step that applied to it");
    }

    // the steps' own problems, then the Traits missing on records in the records' order
    private static List<Problem> Problems(StepIndex index, ReplayState state) =>
        [.. index.Problems.Concat(state.Troubled.Select(k => state.Outcomes[k]).OrderBy(o => o.Order, RecordOrder.By(index.Positions)).SelectMany(o => o.Problems)).Distinct()];
}
