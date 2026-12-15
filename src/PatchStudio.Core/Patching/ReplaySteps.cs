// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's ordered rules as its actions leave them; a rule is found by its content, not by a scan.</summary>
internal sealed class ReplaySteps
{
    private readonly LinkedList<Step> _steps = new();

    // the steps by rule, in order
    private readonly Dictionary<Rule, List<LinkedListNode<Step>>> _byRule = [with(RuleContent.Instance)];
    private int _added;

    /// <summary>The rules in order, each with its place and its layer: a step keeps its place while it stays, and no two steps share one.</summary>
    public IEnumerable<(Rule Rule, IReadOnlyList<int> Place, RuleLayer? Layer)> All => _steps.Select(s => (s.Rule, (IReadOnlyList<int>)s.Place, s.Layer));

    /// <param name="rule">The rule.</param>
    /// <param name="layer">As <see cref="AddRule.Layer"/>.</param>
    public void Add(Rule rule, RuleLayer? layer) => Index(_steps.AddLast(new Step(rule, [_added++], layer)));

    /// <summary>Takes out the first step of the rule; nothing when there is none.</summary>
    public void Remove(Rule rule)
    {
        if (First(rule) is { } node)
        {
            Unindex(node);
            _steps.Remove(node);
        }
    }

    /// <summary>Puts the rules in the place and layer of the first step of the old one, in order; nothing when there is none.</summary>
    public void Replace(Rule old, IReadOnlyList<Rule> rules)
    {
        if (First(old) is not { } node)
        {
            return;
        }
        Unindex(node);
        for (var i = 0; i < rules.Count; i++)
        {
            Index(_steps.AddBefore(node, new Step(rules[i], rules.Count == 1 ? node.Value.Place : [.. node.Value.Place, i], node.Value.Layer)));
        }
        _steps.Remove(node);
    }

    private LinkedListNode<Step>? First(Rule rule) => _byRule.TryGetValue(rule, out var steps) ? steps[0] : null;

    private void Index(LinkedListNode<Step> node)
    {
        if (!_byRule.TryGetValue(node.Value.Rule, out var steps))
        {
            _byRule[node.Value.Rule] = [node];
            return;
        }
        var at = steps.BinarySearch(node, PlaceOrder.Instance);
        steps.Insert(at < 0 ? ~at : at, node);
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
    private sealed record Step(Rule Rule, int[] Place, RuleLayer? Layer);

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
