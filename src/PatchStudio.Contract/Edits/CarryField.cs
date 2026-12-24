// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Carries one of the record's fields as a generated layer stores the record, for a change no other Edit type says.</summary>
/// <param name="Field">The field, by Mutagen's name for it on the record, such as <c>Weight</c> or <c>BodyTemplate</c>.</param>
/// <param name="Value">Names the value the layer stores, another whenever that differs; null when the value is not told apart.</param>
public sealed record CarryField(string Field, string? Value = null) : Change;
