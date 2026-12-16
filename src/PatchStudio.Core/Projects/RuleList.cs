// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Projects;

/// <summary>Ordered rules as actions edit them, each with its layer; a rule is found by its content, the first in order of those alike.</summary>
internal sealed class RuleList
{
    private readonly LinkedList<Step> _steps = new();

    // the steps by rule, in order
    private readonly Dictionary<Rule, List<LinkedListNode<Step>>> _byRule = [with(RuleContent.Instance)];
    private int _added;

    public RuleList()
    {
    }

    /// <param name="rules">The rules to start from, in order.</param>
    public RuleList(IEnumerable<Rule> rules)
    {
        foreach (var rule in rules)
        {
            Add(rule, null);
        }
    }

    /// <summary>The rules in order, each with its layer.</summary>
    public IEnumerable<(Rule Rule, RuleLayer? Layer)> All => _steps.Select(s => (s.Rule, s.Layer));

    /// <summary>The rules in order.</summary>
    public IReadOnlyList<Rule> Rules => [.. _steps.Select(s => s.Rule)];

    /// <param name="rule">The rule.</param>
    /// <param name="layer">As <see cref="AddRule.Layer"/>.</param>
    public void Add(Rule rule, RuleLayer? layer) => Index(_steps.AddLast(new Step(rule, [_added++], layer)));

    /// <summary>Takes out the first of the rule.</summary>
    /// <returns>False when there is none.</returns>
    public bool Remove(Rule rule)
    {
        if (First(rule) is not { } node)
        {
            return false;
        }
        Unindex(node);
        _steps.Remove(node);
        return true;
    }

    /// <summary>Takes out every rule the test holds for.</summary>
    public void RemoveAll(Func<Rule, bool> test)
    {
        for (var node = _steps.First; node is not null;)
        {
            var next = node.Next;
            if (test(node.Value.Rule))
            {
                Unindex(node);
                _steps.Remove(node);
            }
            node = next;
        }
    }

    /// <summary>Puts the rules in the place and layer of the first of the old one, in order.</summary>
    /// <returns>False when there is none.</returns>
    public bool Replace(Rule old, IReadOnlyList<Rule> rules)
    {
        if (First(old) is not { } node)
        {
            return false;
        }
        Unindex(node);
        for (var i = 0; i < rules.Count; i++)
        {
            Index(_steps.AddBefore(node, new Step(rules[i], rules.Count == 1 ? node.Value.Place : [.. node.Value.Place, i], node.Value.Layer)));
        }
        _steps.Remove(node);
        return true;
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

    // a step's place orders it among those alike: one added takes the next number, and the rules replacing a step take its place, followed by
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
