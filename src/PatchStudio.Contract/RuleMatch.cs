// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>A change a matched rule makes.</summary>
/// <param name="Change">The change.</param>
/// <param name="OverriddenBy">The rule whose change stands instead; null when this one stands.</param>
public sealed record MatchedChange(Change Change, RuleSource? OverriddenBy = null);

/// <summary>What the game rolls to tell whether a rule applies, and what it does.</summary>
/// <param name="Percent">The chance the rule itself gives; 100 when only rules before it stand in its way.</param>
/// <param name="OneOf">Changes it makes one of, besides the match's own; empty when it makes the same ones each time.</param>
public sealed record RuleRoll(double Percent, IReadOnlyList<Change> OneOf);

/// <summary>An installed rule a record matches, and what it does to it.</summary>
/// <param name="Source">The rule.</param>
/// <param name="Changes">What it does, in order; for an undecided rule, what it would do.</param>
/// <param name="Decided">False when whether it matches cannot be told, and then it is not applied.</param>
/// <param name="Roll">What the game rolls to decide it, for an undecided rule only a roll keeps from being told; rules so decided come in the order
/// the framework tries them, when it applies only the first that passes.</param>
public sealed record RuleMatch(RuleSource Source, IReadOnlyList<MatchedChange> Changes, bool Decided = true, RuleRoll? Roll = null);
