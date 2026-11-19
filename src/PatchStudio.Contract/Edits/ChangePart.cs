// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>One part of a record a change decides, equal for changes to the same part.</summary>
/// <param name="Kind">What kind of part.</param>
/// <param name="Key">Which one of its kind, such as the field or the keyword; null for a kind a record has one of.</param>
public readonly record struct ChangePart(ChangePartKind Kind, object? Key);
