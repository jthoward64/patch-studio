// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>A rule touching a record: an installed one a runtime framework matches, or one of the project's own.</summary>
/// <param name="Framework">The runtime framework's name; null for the project's own.</param>
/// <param name="Mod">The mod that installs the rule's file; null for none, such as a file in the game folder.</param>
/// <param name="Source">The installed line; null for the project's own.</param>
/// <param name="Changes">What it does to the record, each with the rule that overrides it, if one does.</param>
/// <param name="Decided">False when whether the framework applies it cannot be told.</param>
/// <param name="Roll">What the game rolls to decide it; null when it is decided, or more than a roll keeps it from being told.</param>
/// <param name="Own">The project's own rule, to edit or take back; null for an installed one.</param>
public sealed record RecordRule(string? Framework, string? Mod, RuleSource? Source, IReadOnlyList<MatchedChange> Changes, bool Decided = true, Contract.Rules.Rule? Own = null, RuleRoll? Roll = null);
