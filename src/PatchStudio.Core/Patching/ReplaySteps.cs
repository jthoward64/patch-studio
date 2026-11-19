// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>A project's ordered steps as its actions leave them, each a rule or a Recipe over records; a rule of the project's own is found by
/// its content, not by a scan.</summary>
internal sealed class ReplaySteps
{
    private readonly LinkedList<Step> _steps = new();

    // the project's own rules' steps by rule, in order
    private readonly Dictionary<Rule, SortedSet<LinkedListNode<Step>>> _byRule = [];
    private int _added;

    /// <summary>The steps in order.</summary>
    public IEnumerable<(Rule Rule, string? Recipe)> All => _steps.Select(s => (s.Rule, s.Recipe));

    /// <param name="rule">The rule; for a Recipe, its records with no changes.</param>
    /// <param name="recipe">The Recipe's qualified name, if the step is one.</param>
    public void Add(Rule rule, string? recipe)
    {
        var node = _steps.AddLast(new Step(rule, recipe, [_added++]));
        if (recipe is null)
        {
            Index(node);
        }
    }

    /// <summary>Takes out the first step of the rule; nothing when there is none.</summary>
    public void Remove(Rule rule)
    {
        if (First(rule) is { } node)
        {
            Unindex(node);
            _steps.Remove(node);
        }
    }

    /// <summary>Puts the rules in the place of the first step of the old one, in order; nothing when there is none.</summary>
    public void Replace(Rule old, IReadOnlyList<Rule> rules)
    {
        if (First(old) is not { } node)
        {
            return;
        }
        Unindex(node);
        for (var i = 0; i < rules.Count; i++)
        {
            Index(_steps.AddBefore(node, new Step(rules[i], null, rules.Count == 1 ? node.Value.Place : [.. node.Value.Place, i])));
        }
        _steps.Remove(node);
    }

    private LinkedListNode<Step>? First(Rule rule) => _byRule.TryGetValue(rule, out var steps) ? steps.Min : null;

    private void Index(LinkedListNode<Step> node)
    {
        if (!_byRule.TryGetValue(node.Value.Rule, out var steps))
        {
            _byRule[node.Value.Rule] = steps = [with(PlaceOrder.Instance)];
        }
        steps.Add(node);
    }

    private void Unindex(LinkedListNode<Step> node)
    {
        var steps = _byRule[node.Value.Rule];
        steps.Remove(node);
        if (steps.Count == 0)
        {
            _byRule.Remove(node.Value.Rule);
        }
    }

    // a step's place orders it among the others: one added takes the next number, and the rules replacing a step take its place, followed by
    // their index when there are several; no two live steps share a place, nor is one's place the start of another's
    private sealed record Step(Rule Rule, string? Recipe, int[] Place);

    private sealed class PlaceOrder : IComparer<LinkedListNode<Step>>
    {
        public static readonly PlaceOrder Instance = new();

        public int Compare(LinkedListNode<Step>? x, LinkedListNode<Step>? y)
        {
            var (a, b) = (x!.Value.Place, y!.Value.Place);
            for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
            {
                if (a[i] != b[i])
                {
                    return a[i].CompareTo(b[i]);
                }
            }
            return a.Length.CompareTo(b.Length);
        }
    }
}
