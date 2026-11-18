// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Rules;

/// <summary>A roll the game makes per record; only certain at 100 percent or more.</summary>
/// <param name="Percent">The chance of matching.</param>
public sealed record Chance(double Percent) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => Percent >= 100 ? static _ => true : static _ => null;

    internal override int Cost() => Percent >= 100 ? FilterCost.Identity : FilterCost.Undecided;

    internal override (bool True, bool False) Outcomes() => (Percent >= 100, false);
}
