// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Tests.Import;

/// <summary>A rule file's rules that run a test's code each time they are read through, as counting their Edits reads them.</summary>
internal sealed class WatchedRules(IReadOnlyList<Rule> rules, Action read) : IReadOnlyList<Rule>
{
    public int Count => rules.Count;

    public Rule this[int index] => rules[index];

    public IEnumerator<Rule> GetEnumerator()
    {
        read();
        return rules.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
