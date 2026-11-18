// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>Which rules' changes later rules override, for rules applied one after another to a record.</summary>
public static class RuleOverrides
{
    /// <summary>Marks each change a later rule's change to the same part overrides with that rule; changes already marked, and rules
    /// whose match cannot be told, are left as they are and decide nothing.</summary>
    /// <param name="rules">The rules in the order applied.</param>
    /// <param name="source">A rule's line; null for one that has none, which then overrides no other.</param>
    /// <param name="decided">Whether the rule is applied.</param>
    /// <param name="changes">A rule's changes.</param>
    /// <param name="with">The rule with its changes marked.</param>
    public static IReadOnlyList<T> Mark<T>(
        IReadOnlyList<T> rules, Func<T, RuleSource?> source, Func<T, bool> decided, Func<T, IReadOnlyList<MatchedChange>> changes,
        Func<T, IReadOnlyList<MatchedChange>, T> with)
    {
        Dictionary<(string, object?), int> last = [];
        for (var i = 0; i < rules.Count; i++)
        {
            if (!decided(rules[i]))
            {
                continue;
            }
            foreach (var change in changes(rules[i]).Where(c => c.OverriddenBy is null))
            {
                if (ChangeParts.Of(change.Change) is { } part)
                {
                    last[part] = i;
                }
            }
        }
        return
        [
            .. rules.Select((rule, i) => decided(rule)
                ? with(rule, [.. changes(rule).Select(c => c.OverriddenBy is null && ChangeParts.Of(c.Change) is { } part && last[part] != i && source(rules[last[part]]) is { } by && by != source(rule)
                    ? c with { OverriddenBy = by }
                    : c)])
                : rule),
        ];
    }
}
