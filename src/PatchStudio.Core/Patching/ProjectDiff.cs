// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What one step changed in a project, worked out from the project before and after it, holding only what differs.</summary>
internal sealed class ProjectDiff
{
    // the project's other parts before and after, holding its own collections by reference; layers and flags are left empty, and the registry is never
    // taken from them
    private readonly Project _shellBefore;
    private readonly Project _shellAfter;
    private readonly IReadOnlyList<string> _orderBefore;
    private readonly IReadOnlyList<string> _orderAfter;
    // layers changed, added or removed: before and after, null where one side has none
    private readonly List<LayerChange> _layers = [];
    private readonly EntryChanges<FlagKind> _flags;
    private readonly EntryChanges<IReadOnlySet<string>> _dismissals;

    private ProjectDiff(Project before, Project after)
    {
        (_shellBefore, _shellAfter) = (Shell(before), Shell(after));
        (_orderBefore, _orderAfter) = ([.. before.Layers.Select(l => l.Id)], [.. after.Layers.Select(l => l.Id)]);
        var old = before.Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        foreach (var layer in after.Layers)
        {
            var was = old.GetValueOrDefault(layer.Id);
            old.Remove(layer.Id);
            if (!ReferenceEquals(was, layer))
            {
                _layers.Add(LayerChange.Between(was, layer));
            }
        }
        _layers.AddRange(old.Values.Select(l => LayerChange.Between(l, null)));
        _flags = EntryChanges<FlagKind>.Between(before.Flags, after.Flags);
        _dismissals = EntryChanges<IReadOnlySet<string>>.Between(before.Dismissals, after.Dismissals);
    }

    /// <summary>The layers the step changed, before and after it, without their rules.</summary>
    public IEnumerable<RulesLayer> Layers => _layers.SelectMany(c => new[] { c.Before, c.After }).OfType<RulesLayer>();

    public static ProjectDiff Between(Project before, Project after) => new(before, after);

    /// <summary>The project before the step, from the one after it.</summary>
    public Project Undo(Project after) => Apply(after, _shellBefore, _orderBefore, forward: false);

    /// <summary>The project after the step, from the one before it.</summary>
    public Project Redo(Project before) => Apply(before, _shellAfter, _orderAfter, forward: true);

    /// <summary>The same change with every project named so.</summary>
    public ProjectDiff Renamed(string name) => new(this, name);

    private ProjectDiff(ProjectDiff diff, string name)
    {
        (_shellBefore, _shellAfter) = (diff._shellBefore with { Name = name }, diff._shellAfter with { Name = name });
        (_orderBefore, _orderAfter, _layers, _flags, _dismissals) = (diff._orderBefore, diff._orderAfter, diff._layers, diff._flags, diff._dismissals);
    }

    private Project Apply(Project from, Project shell, IReadOnlyList<string> order, bool forward)
    {
        var layers = from.Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        foreach (var change in _layers)
        {
            var id = (change.Before ?? change.After)!.Id;
            if (change.Apply(layers.GetValueOrDefault(id), forward) is { } layer)
            {
                layers[id] = layer;
            }
            else
            {
                layers.Remove(id);
            }
        }
        return shell with
        {
            Layers = [.. order.Select(id => layers[id])],
            Flags = _flags.Apply(from.Flags, forward),
            Dismissals = _dismissals.Apply(from.Dismissals, forward),
            Ids = from.Ids,
            LastExport = from.LastExport,
        };
    }

    private static Project Shell(Project project) =>
        project with { Layers = [], Flags = new Dictionary<FormKey, FlagKind>(), Dismissals = new Dictionary<FormKey, IReadOnlySet<string>>() };

    // a record's entries changed: before and after, absent where a side has none
    private sealed class EntryChanges<TValue>
        where TValue : notnull
    {
        private readonly List<(FormKey Record, TValue? Before, TValue? After, bool Had, bool Has)> _changes = [];

        public static EntryChanges<TValue> Between(IReadOnlyDictionary<FormKey, TValue> before, IReadOnlyDictionary<FormKey, TValue> after)
        {
            var changes = new EntryChanges<TValue>();
            if (!ReferenceEquals(before, after))
            {
                foreach (var record in before.Keys.Union(after.Keys))
                {
                    var (had, has) = (before.TryGetValue(record, out var was), after.TryGetValue(record, out var now));
                    if (had != has || !Equals(was, now))
                    {
                        changes._changes.Add((record, was, now, had, has));
                    }
                }
            }
            return changes;
        }

        public IReadOnlyDictionary<FormKey, TValue> Apply(IReadOnlyDictionary<FormKey, TValue> from, bool forward)
        {
            if (_changes.Count == 0)
            {
                return from;
            }
            var changed = new Dictionary<FormKey, TValue>(from);
            foreach (var (record, before, after, had, has) in _changes)
            {
                if (forward ? has : had)
                {
                    changed[record] = (forward ? after : before)!;
                }
                else
                {
                    changed.Remove(record);
                }
            }
            return changed;
        }
    }

    // a layer's change: its parts other than rules as before and after, and the rules as a slice replaced between the unchanged start and end
    private sealed record LayerChange(RulesLayer? Before, RulesLayer? After, int At, IReadOnlyList<Rule> Removed, IReadOnlyList<Rule> Inserted)
    {
        public static LayerChange Between(RulesLayer? before, RulesLayer? after)
        {
            if (before is null || after is null)
            {
                return new(before, after, 0, [], []);
            }
            var (old, now) = (before.Rules, after.Rules);
            var start = 0;
            while (start < old.Count && start < now.Count && ReferenceEquals(old[start], now[start]))
            {
                start++;
            }
            var end = 0;
            while (end < old.Count - start && end < now.Count - start && ReferenceEquals(old[old.Count - 1 - end], now[now.Count - 1 - end]))
            {
                end++;
            }
            // the rules are kept as slices, the rest of each side with no rules
            return new(before with { Rules = [] }, after with { Rules = [] }, start, [.. old.Skip(start).Take(old.Count - start - end)], [.. now.Skip(start).Take(now.Count - start - end)]);
        }

        // the layer on the other side of the change from the one given; null where that side has none
        public RulesLayer? Apply(RulesLayer? from, bool forward)
        {
            var target = forward ? After : Before;
            if (target is null || from is null || (forward ? Before : After) is null)
            {
                return target;
            }
            var (taken, put) = forward ? (Removed, Inserted) : (Inserted, Removed);
            List<Rule> rules = [.. from.Rules.Take(At), .. put, .. from.Rules.Skip(At + taken.Count)];
            return target with { Rules = rules };
        }
    }
}
