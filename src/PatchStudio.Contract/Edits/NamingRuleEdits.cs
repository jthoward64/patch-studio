// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>
/// An entry a Fallout 4 instance naming rule gives items carrying a keyword, in one of the rule sets placed before the rule's own.
/// Entries for the same set share it, and the game takes the first in each set whose keywords the item has.
/// </summary>
/// <param name="Set">Which added rule set, from 0, the first in the name.</param>
/// <param name="Text">The entry's text, such as <c>[Pistol]</c>.</param>
/// <param name="Keyword">The keyword an item needs for the entry.</param>
public sealed record AddNamingRuleEntry(int Set, string Text, KeywordRef Keyword) : Change;
