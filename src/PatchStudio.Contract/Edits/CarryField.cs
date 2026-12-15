// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Carries one of the record's fields as a generated layer stores the record, for a change no other Edit type says.</summary>
/// <param name="Layer">The ID of the layer storing the record.</param>
/// <param name="Field">The field, by Mutagen's name for it on the record, such as <c>Weight</c> or <c>BodyTemplate</c>.</param>
public sealed record CarryField(string Layer, string Field) : Change;
