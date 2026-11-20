// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>Rules by content, each rule instance's hash worked out once.</summary>
internal sealed class RuleContent : IEqualityComparer<Rule>
{
    public static readonly RuleContent Instance = new();

    // rules are immutable, so an instance's hash never changes
    private static readonly ConditionalWeakTable<Rule, StrongBox<int>> Hashes = [];

    public bool Equals(Rule? x, Rule? y) => ReferenceEquals(x, y) || (x is not null && y is not null && GetHashCode(x) == GetHashCode(y) && x.Equals(y));

    public int GetHashCode(Rule rule) => Hashes.GetValue(rule, r => new StrongBox<int>(r.GetHashCode())).Value;
}
