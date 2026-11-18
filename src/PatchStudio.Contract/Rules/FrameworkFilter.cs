// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Rules;

/// <summary>A filter of one framework that no other filter expresses yet: kept as written so its rule writes back; never decided.</summary>
/// <param name="Framework">The framework's writer ID, such as <c>robco</c>.</param>
/// <param name="Key">The filter's key as the framework names it.</param>
/// <param name="Value">Its value as written.</param>
public sealed record FrameworkFilter(string Framework, string Key, string Value) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => static _ => null;

    internal override int Cost() => FilterCost.Undecided;

    internal override (bool True, bool False) Outcomes() => (false, false);
}
