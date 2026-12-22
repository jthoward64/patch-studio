// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Tests;

// a match's changes are a list, which records compare by reference
internal sealed class RuleMatchComparer : IEqualityComparer<RuleMatch>
{
    public static RuleMatchComparer Instance { get; } = new();

    public bool Equals(RuleMatch? x, RuleMatch? y) =>
        x is not null && y is not null && x.Source == y.Source && x.Decided == y.Decided && x.Changes.SequenceEqual(y.Changes)
        && x.Roll?.Percent == y.Roll?.Percent && (x.Roll?.OneOf ?? []).SequenceEqual(y.Roll?.OneOf ?? []);

    public int GetHashCode(RuleMatch obj) => obj.Source.GetHashCode();
}
