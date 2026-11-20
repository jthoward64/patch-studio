// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Renames a Fallout 4 weapon's or armor's object templates of one name, which name the items made from them.</summary>
/// <param name="From">The templates' name now.</param>
/// <param name="To">Their new name.</param>
public sealed record RenameObjectTemplates(string From, string To) : Change;
