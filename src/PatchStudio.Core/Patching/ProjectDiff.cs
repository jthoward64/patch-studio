// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What one step changed in a project, worked out from the project before and after it, holding only what differs.</summary>
internal sealed class ProjectDiff
{
    // the project's other parts before and after, holding its own collections by reference; layers and flags are left empty
    private readonly Project _shellBefore;
    private readonly Project _shellAfter;
    private readonly IReadOnlyList<string> _orderBefore;
    private readonly IReadOnlyList<string> _orderAfter;
    // layers changed, added or removed: before and after, null where one side has none
    private readonly List<LayerChange> _layers = [];
    // flags changed: before and after, None where a record has none
    private readonly List<(FormKey Record, FlagKind Before, FlagKind After)> _flags = [];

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
        if (!ReferenceEquals(before.Flags, after.Flags))
        {
            foreach (var record in before.Flags.Keys.Union(after.Flags.Keys))
            {
                var (was, now) = (before.Flags.GetValueOrDefault(record), after.Flags.GetValueOrDefault(record));
                if (was != now)
                {
                    _flags.Add((record, was, now));
                }
            }
        }
    }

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
        (_orderBefore, _orderAfter, _layers, _flags) = (diff._orderBefore, diff._orderAfter, diff._layers, diff._flags);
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
        var flags = from.Flags;
        if (_flags.Count > 0)
        {
            var changed = new Dictionary<FormKey, FlagKind>(from.Flags);
            foreach (var (record, before, after) in _flags)
            {
                if ((forward ? after : before) is var kind && kind != FlagKind.None)
                {
                    changed[record] = kind;
                }
                else
                {
                    changed.Remove(record);
                }
            }
            flags = changed;
        }
        return shell with { Layers = [.. order.Select(id => layers[id])], Flags = flags };
    }

    private static Project Shell(Project project) => project with { Layers = [], Flags = new Dictionary<FormKey, FlagKind>() };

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
