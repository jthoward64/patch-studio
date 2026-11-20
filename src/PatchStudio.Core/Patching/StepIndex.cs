// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's steps as its actions leave them, found by the records and record types they are limited to.</summary>
internal sealed class StepIndex
{
    private readonly Dictionary<ReplayStep, int> _positions = [];
    private readonly Dictionary<FormKey, Naming> _byForm = [];
    private readonly Dictionary<string, List<int>> _byType = [with(StringComparer.Ordinal)];
    private readonly List<Problem> _problems = [];
    private readonly Dictionary<FormKey, FlagKind> _flags = [];

    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    /// <param name="compile">Compiles a rule.</param>
    /// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
    /// <param name="typed">Whether rules limited to record types reach those types' records; when not, they are left out as naming nothing.</param>
    /// <param name="only">The records the steps are found for, a step naming none of them found for none and its problems left out; every record when null.</param>
    public StepIndex(
        IEnumerable<ProjectAction> actions, Func<Rule, CompiledRule> compile, Func<FormKey, IRecordContext?> records, bool typed, IReadOnlySet<FormKey>? only = null)
    {
        Steps = [.. ProjectReplay.Steps(actions, _flags).Select(s => new ReplayStep(s.Rule, s.Place, compile(s.Rule)))];
        for (var position = 0; position < Steps.Count; position++)
        {
            var step = Steps[position];
            _positions[step] = position;
            if (step.Forms is { } forms)
            {
                if (only is not null && !RuleForms.Of(step.Rule.Filter)!.Overlaps(only))
                {
                    continue;
                }
                foreach (var form in forms)
                {
                    if (_byForm.TryGetValue(form, out var named))
                    {
                        named.Positions.Add(position);
                    }
                    else if (records(form) is { } record)
                    {
                        _byForm[form] = new Naming(record, [position]);
                    }
                    else
                    {
                        _problems.Add(new RecordGone(form) { Rule = step.Rule });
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
                _problems.Add(new RuleWithoutTargets { Rule = step.Rule });
            }
        }
    }

    public IReadOnlyList<ReplayStep> Steps { get; }

    /// <summary>The steps' rules, in order.</summary>
    public IReadOnlyList<Rule> Rules => [.. Steps.Select(s => s.Rule)];

    /// <summary>Records the steps name or no longer find, and rules naming nothing, in step order.</summary>
    public IReadOnlyList<Problem> Problems => _problems;

    /// <summary>Each record's last flag.</summary>
    public IReadOnlyDictionary<FormKey, FlagKind> Flags => _flags;

    /// <summary>The record types rules are limited to.</summary>
    public IEnumerable<string> Types => _byType.Keys;

    /// <summary>The records steps name, each as found when the steps were indexed.</summary>
    public IEnumerable<(FormKey Key, IRecordContext Record)> Named => _byForm.Select(n => (n.Key, n.Value.Record));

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

    private sealed record Naming(IRecordContext Record, List<int> Positions);
}
