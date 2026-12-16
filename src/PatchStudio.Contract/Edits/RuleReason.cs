// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>The installed rule line that decided a Recipe's suggestion, and why, in the Recipe's words.</summary>
/// <param name="Rule">The rule line.</param>
/// <param name="Reason">The suggestion's reason, the same for every record the rule decides.</param>
public sealed record RuleReason(RuleSource Rule, string Reason);
