// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>What the game rolls an NPC's stat from: the installed ranges with the project's over them.</summary>
/// <param name="Range">The range.</param>
/// <param name="Scale">What the framework multiplies every NPC's rolled value by, on top of the range's own multiplier.</param>
/// <param name="Filter">The installed rule that gives the range; null for the project's own.</param>
public sealed record StatRoll(StatRange Range, double Scale, RuleSource? Filter)
{
    /// <summary>The lowest value an actor ends up with.</summary>
    public double Min => Range.Min * Range.Mult * Scale;

    /// <summary>The highest value an actor ends up with.</summary>
    public double Max => Range.Max * Range.Mult * Scale;
}
