// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Rules;

/// <summary>A roll the game makes per record; only certain at 100 percent or more.</summary>
/// <param name="Percent">The chance of matching.</param>
public sealed record Chance(double Percent) : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => Percent >= 100 ? true : null;
}
