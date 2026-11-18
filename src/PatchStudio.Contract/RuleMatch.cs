// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>An installed rule a record matches, and what it does to it; a later rule may override some of that.</summary>
/// <param name="Source">The rule.</param>
/// <param name="Changes">What it does, in order; for an undecided rule, what it would do.</param>
/// <param name="Decided">False when whether it matches cannot be told, and then it is not applied.</param>
public sealed record RuleMatch(RuleSource Source, IReadOnlyList<Change> Changes, bool Decided = true);
