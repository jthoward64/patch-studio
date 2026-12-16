// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's steps as its actions leave them, found by the records and record types they are limited to.</summary>
/// <remarks>
/// Kept between changes: an update keeps as the same steps the longest run of rules still in the same order, by instance, and tells the steps
/// taken out and added. A record found for a step stays as found until the records the project creates are made again; one not found is
/// looked for again at each update.
/// </remarks>
/// <param name="compile">Compiles a rule.</param>
/// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
/// <param name="typed">Whether rules limited to record types reach those types' records; when not, they are left out as naming nothing.</param>
/// <param name="only">The records the steps are found for, a step naming none of them found for none and its problems left out; every record when null.</param>
internal sealed class StepIndex(Func<Rule, CompiledRule> compile, Func<FormKey, IRecordContext?> records, bool typed, IReadOnlySet<FormKey>? only = null)
{
    private readonly List<ReplayStep> _steps = [];
    private readonly Dictionary<FormKey, Naming> _byForm = [];
    // each form looked up so far, null for one not found
    private readonly Dictionary<FormKey, IRecordContext?> _found = [];
    // the forms steps name that were not found, with the positions naming each
    private readonly Dictionary<FormKey, List<int>> _gone = [];
    private readonly Dictionary<string, List<int>> _byType = [with(StringComparer.Ordinal)];
    private readonly List<int> _untargeted = [];

    /// <summary>Brings the index to the actions, keeping as the same steps the longest run of rules still in the same order.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    /// <param name="recreated">The records the project creates that were made again or are gone, looked for again.</param>
    public StepChanges Update(IEnumerable<ProjectAction> actions, IReadOnlyCollection<FormKey> recreated)
    {
        var flags = new Dictionary<FormKey, FlagKind>();
        var all = ProjectReplay.Steps(actions, flags).ToList();
        List<Rule> listed = [.. all.Select(s => s.Rule)];
        var kept = StepMatch.Kept(_steps, listed, [.. all.Select(s => s.Layer)]);
        var keeping = kept.OfType<ReplayStep>().ToHashSet();
        List<ReplayStep> removed = [.. _steps.Where(s => !keeping.Contains(s))];
        List<ReplayStep> steps = [.. listed.Select((rule, i) => kept[i] ?? new ReplayStep(rule, compile(rule), all[i].Layer))];
        List<ReplayStep> added = [.. steps.Where(s => !keeping.Contains(s))];

        // only these can be found otherwise than before
        var found = new Dictionary<FormKey, IRecordContext?>();
        foreach (var form in removed.Concat(added).SelectMany(s => s.Forms ?? []).Concat(recreated).Concat(_gone.Keys))
        {
            found.TryAdd(form, NamedRecord(form));
        }
        foreach (var form in (IEnumerable<FormKey>)[.. recreated, .. _gone.Keys])
        {
            _found.Remove(form);
        }

        _steps.Clear();
        _byForm.Clear();
        _gone.Clear();
        _byType.Clear();
        _untargeted.Clear();
        Positions = new Dictionary<ReplayStep, int>(steps.Count);
        foreach (var step in steps)
        {
            Index(step);
        }
        Types = [.. _byType.Keys.Order(StringComparer.Ordinal)];
        var flagsBefore = Flags;
        Flags = flags;
        return new StepChanges(removed, added, [.. found.Where(f => !ReferenceEquals(f.Value, NamedRecord(f.Key))).Select(f => f.Key)], flagsBefore);
    }

    /// <summary>Each step's position, a new dictionary at each update.</summary>
    public IReadOnlyDictionary<ReplayStep, int> Positions { get; private set; } = new Dictionary<ReplayStep, int>();

    public IReadOnlyList<ReplayStep> Steps => _steps;

    /// <summary>The steps' rules, in order.</summary>
    public IReadOnlyList<Rule> Rules => [.. _steps.Select(s => s.Rule)];

    /// <summary>Records the steps name or no longer find, and rules naming nothing, in step order.</summary>
    public IReadOnlyList<Problem> Problems =>
    [
        .. _gone.SelectMany(g => g.Value.Select(p => (Position: p, Form: Order(p, g.Key), Problem: (Problem)new RecordGone(g.Key) { Rule = _steps[p].Rule })))
            .Concat(_untargeted.Select(p => (Position: p, Form: 0, Problem: (Problem)new RuleWithoutTargets { Rule = _steps[p].Rule })))
            .OrderBy(p => p.Position)
            .ThenBy(p => p.Form)
            .Select(p => p.Problem),
    ];

    /// <summary>Each record's last flag.</summary>
    public IReadOnlyDictionary<FormKey, FlagKind> Flags { get; private set; } = new Dictionary<FormKey, FlagKind>();

    /// <summary>The record types rules are limited to, in ordinal order.</summary>
    public IReadOnlyList<string> Types { get; private set; } = [];

    /// <summary>The step's position; -1 when it is not among the steps.</summary>
    public int PositionOf(ReplayStep step) => Positions.GetValueOrDefault(step, -1);

    /// <summary>A record steps name, as found when the steps were indexed; null when none names it or it was not found.</summary>
    public IRecordContext? NamedRecord(FormKey record) => _byForm.GetValueOrDefault(record)?.Record;

    /// <summary>The positions of the steps limited to the type, ascending.</summary>
    public IReadOnlyList<int> OfType(string type) => _byType.GetValueOrDefault(type) ?? [];

    /// <summary>The positions of the steps that may apply to the record, ascending: those naming it, and those limited to the types it is listed under.</summary>
    public IEnumerable<int> StepsFor(FormKey record, IEnumerable<string> listedUnder)
    {
        IEnumerable<int> named = _byForm.GetValueOrDefault(record)?.Positions ?? [];
        return listedUnder.Aggregate(named, (merged, type) => Merge(merged, OfType(type)));
    }

    /// <summary>Two ascending sequences of positions as one, each position once.</summary>
    public static IEnumerable<int> Merge(IEnumerable<int> first, IEnumerable<int> second)
    {
        using var a = first.GetEnumerator();
        using var b = second.GetEnumerator();
        var (hasA, hasB) = (a.MoveNext(), b.MoveNext());
        while (hasA || hasB)
        {
            if (hasA && hasB && a.Current == b.Current)
            {
                yield return a.Current;
                (hasA, hasB) = (a.MoveNext(), b.MoveNext());
            }
            else if (!hasB || (hasA && a.Current < b.Current))
            {
                yield return a.Current;
                hasA = a.MoveNext();
            }
            else
            {
                yield return b.Current;
                hasB = b.MoveNext();
            }
        }
    }

    private void Index(ReplayStep step)
    {
        var position = _steps.Count;
        _steps.Add(step);
        ((Dictionary<ReplayStep, int>)Positions)[step] = position;
        if (step.Forms is { } forms)
        {
            if (only is not null && !Shared(RuleForms.Of(step.Rule.Filter)!, only))
            {
                return;
            }
            foreach (var form in forms)
            {
                if (_byForm.TryGetValue(form, out var named))
                {
                    named.Positions.Add(position);
                }
                else if (_gone.TryGetValue(form, out var missing))
                {
                    missing.Add(position);
                }
                else if (Lookup(form) is { } record)
                {
                    _byForm[form] = new Naming(record, [position]);
                }
                else
                {
                    _gone[form] = [position];
                }
            }
        }
        else if (step.Types is { } types && typed)
        {
            foreach (var type in types)
            {
                if (!_byType.TryGetValue(type, out var positions))
                {
                    _byType[type] = positions = [];
                }
                positions.Add(position);
            }
        }
        else
        {
            _untargeted.Add(position);
        }
    }

    private IRecordContext? Lookup(FormKey form)
    {
        if (!_found.TryGetValue(form, out var record))
        {
            _found[form] = record = records(form);
        }
        return record;
    }

    // whether the sets have a form in common, looking up the larger one
    private static bool Shared(IReadOnlySet<FormKey> first, IReadOnlySet<FormKey> second) =>
        first.Count <= second.Count ? first.Any(second.Contains) : second.Any(first.Contains);

    // the form's place among those its step names, ordering a step's problems as the step names them
    private int Order(int position, FormKey form) => _steps[position].PlaceOf(form);

    private sealed record Naming(IRecordContext Record, List<int> Positions);
}

/// <summary>What an update did to a <see cref="StepIndex"/>.</summary>
/// <param name="Removed">The steps it took out, those indexed again among them.</param>
/// <param name="Added">The steps it indexed, those indexed again among them.</param>
/// <param name="Found">The forms steps name found otherwise than before: newly named or no longer, found or no longer, or found as another record.</param>
/// <param name="FlagsBefore">The flags before.</param>
internal sealed record StepChanges(IReadOnlyList<ReplayStep> Removed, IReadOnlyList<ReplayStep> Added, IReadOnlyList<FormKey> Found, IReadOnlyDictionary<FormKey, FlagKind> FlagsBefore);
