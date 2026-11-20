// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's steps as its actions leave them, found by the records and record types they are limited to.</summary>
/// <remarks>
/// Kept between changes, an update indexing again only the steps from the first that differs. A record found for a step stays as found
/// until the records the project creates are made again; one not found is looked for again at each update.
/// </remarks>
/// <param name="compile">Compiles a rule.</param>
/// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
/// <param name="typed">Whether rules limited to record types reach those types' records; when not, they are left out as naming nothing.</param>
/// <param name="only">The records the steps are found for, a step naming none of them found for none and its problems left out; every record when null.</param>
internal sealed class StepIndex(Func<Rule, CompiledRule> compile, Func<FormKey, IRecordContext?> records, bool typed, IReadOnlySet<FormKey>? only = null)
{
    private readonly List<ReplayStep> _steps = [];
    private readonly Dictionary<ReplayStep, int> _positions = [];
    private readonly Dictionary<FormKey, Naming> _byForm = [];
    // the forms steps name that were not found, with the positions naming each
    private readonly Dictionary<FormKey, List<int>> _gone = [];
    private readonly Dictionary<string, List<int>> _byType = [with(StringComparer.Ordinal)];
    private readonly List<int> _untargeted = [];

    /// <summary>Brings the index to the actions, keeping the steps it shares with them from the first.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    /// <param name="recreated">The records the project creates that were made again or are gone, looked for again.</param>
    public StepChanges Update(IEnumerable<ProjectAction> actions, IReadOnlyCollection<FormKey> recreated)
    {
        var flags = new Dictionary<FormKey, FlagKind>();
        var listed = ProjectReplay.Steps(actions, flags).ToList();
        var kept = 0;
        while (kept < listed.Count && kept < _steps.Count && ReferenceEquals(listed[kept].Rule, _steps[kept].Rule) && listed[kept].Place.SequenceEqual(_steps[kept].Place))
        {
            kept++;
        }
        var removed = _steps[kept..];
        List<ReplayStep> added = [.. listed[kept..].Select(s => new ReplayStep(s.Rule, s.Place, compile(s.Rule)))];

        // only these can be found otherwise than before
        var found = new Dictionary<FormKey, IRecordContext?>();
        foreach (var form in removed.Concat(added).SelectMany(s => s.Forms ?? []).Concat(recreated).Concat(_gone.Keys))
        {
            found.TryAdd(form, NamedRecord(form));
        }

        Truncate(kept);
        foreach (var form in (IEnumerable<FormKey>)[.. recreated, .. _gone.Keys])
        {
            LookAgain(form);
        }
        foreach (var step in added)
        {
            Index(step);
        }
        Types = [.. _byType.Keys.Order(StringComparer.Ordinal)];
        var flagsBefore = Flags;
        Flags = flags;
        return new StepChanges(removed, added, [.. found.Where(f => !ReferenceEquals(f.Value, NamedRecord(f.Key))).Select(f => f.Key)], flagsBefore);
    }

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
    public int PositionOf(ReplayStep step) => _positions.GetValueOrDefault(step, -1);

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
        _positions[step] = position;
        if (step.Forms is { } forms)
        {
            if (only is not null && !RuleForms.Of(step.Rule.Filter)!.Overlaps(only))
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
                else if (records(form) is { } record)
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

    // takes out the steps from the position on, and the forms and types only they named
    private void Truncate(int from)
    {
        foreach (var step in _steps[from..])
        {
            _positions.Remove(step);
            foreach (var form in step.Forms ?? [])
            {
                if (_byForm.TryGetValue(form, out var named) && Before(named.Positions, from))
                {
                    _byForm.Remove(form);
                }
                else if (_gone.TryGetValue(form, out var missing) && Before(missing, from))
                {
                    _gone.Remove(form);
                }
            }
            foreach (var type in step.Types ?? [])
            {
                if (_byType.TryGetValue(type, out var positions) && Before(positions, from))
                {
                    _byType.Remove(type);
                }
            }
        }
        Before(_untargeted, from);
        _steps.RemoveRange(from, _steps.Count - from);
    }

    // a named form looked for again, moving between found and not found
    private void LookAgain(FormKey form)
    {
        var positions = _byForm.Remove(form, out var named) ? named.Positions : _gone.Remove(form, out var missing) ? missing : null;
        if (positions is not null)
        {
            if (records(form) is { } record)
            {
                _byForm[form] = new Naming(record, positions);
            }
            else
            {
                _gone[form] = positions;
            }
        }
    }

    // the form's place among those its step names, ordering a step's problems as the step names them
    private int Order(int position, FormKey form) => _steps[position].Forms!.Index().First(f => f.Item == form).Index;

    // takes the positions from one on off ascending positions; true when none is left
    private static bool Before(List<int> positions, int from)
    {
        var keep = positions.Count;
        while (keep > 0 && positions[keep - 1] >= from)
        {
            keep--;
        }
        positions.RemoveRange(keep, positions.Count - keep);
        return keep == 0;
    }

    private sealed record Naming(IRecordContext Record, List<int> Positions);
}

/// <summary>What an update did to a <see cref="StepIndex"/>.</summary>
/// <param name="Removed">The steps it took out, those indexed again among them.</param>
/// <param name="Added">The steps it indexed, those indexed again among them.</param>
/// <param name="Found">The forms steps name found otherwise than before: newly named or no longer, found or no longer, or found as another record.</param>
/// <param name="FlagsBefore">The flags before.</param>
internal sealed record StepChanges(IReadOnlyList<ReplayStep> Removed, IReadOnlyList<ReplayStep> Added, IReadOnlyList<FormKey> Found, IReadOnlyDictionary<FormKey, FlagKind> FlagsBefore);
