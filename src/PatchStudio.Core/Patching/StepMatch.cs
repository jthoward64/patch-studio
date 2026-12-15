// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

internal static class StepMatch
{
    /// <summary>For each rule, the step it stays as: the longest run of steps whose rules, by instance, are still in the same order among the rules,
    /// in the same layer.</summary>
    /// <param name="steps">The steps as they were.</param>
    /// <param name="rules">The rules as they are.</param>
    /// <param name="layers">Each rule's layer, as <see cref="Projects.AddRule.Layer"/>.</param>
    /// <returns>A step for each rule kept, null for each rule new, moved or now in another layer.</returns>
    public static ReplayStep?[] Kept(IReadOnlyList<ReplayStep> steps, IReadOnlyList<Rule> rules, IReadOnlyList<Projects.RuleLayer?> layers)
    {
        var kept = new ReplayStep?[rules.Count];
        // each rule instance's steps, in order, so a rule listed twice keeps its steps in turn
        var byRule = new Dictionary<Rule, Queue<int>>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < steps.Count; i++)
        {
            if (!byRule.TryGetValue(steps[i].Rule, out var at))
            {
                byRule[steps[i].Rule] = at = [];
            }
            at.Enqueue(i);
        }
        var was = new int[rules.Count];
        for (var j = 0; j < rules.Count; j++)
        {
            was[j] = byRule.TryGetValue(rules[j], out var at) && at.Count > 0 && at.Dequeue() is var old && Equals(steps[old].Layer, layers[j]) ? old : -1;
        }
        foreach (var j in Increasing(was))
        {
            kept[j] = steps[was[j]];
        }
        return kept;
    }

    // the indices of a longest strictly increasing run of the non-negative values, patience sorting
    private static List<int> Increasing(int[] values)
    {
        List<int> tails = [];
        var previous = new int[values.Length];
        for (var j = 0; j < values.Length; j++)
        {
            if (values[j] < 0)
            {
                continue;
            }
            var (low, high) = (0, tails.Count);
            while (low < high)
            {
                var middle = (low + high) / 2;
                (low, high) = values[tails[middle]] < values[j] ? (middle + 1, high) : (low, middle);
            }
            previous[j] = low > 0 ? tails[low - 1] : -1;
            if (low == tails.Count)
            {
                tails.Add(j);
            }
            else
            {
                tails[low] = j;
            }
        }
        var run = new List<int>(tails.Count);
        for (var j = tails.Count > 0 ? tails[^1] : -1; j >= 0; j = previous[j])
        {
            run.Add(j);
        }
        return run;
    }
}
