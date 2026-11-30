// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Previews;

/// <param name="Covered">Whether any installed preview shows records of this kind.</param>
/// <param name="Shown">The previews with something to show for the record.</param>
/// <param name="Record">The preview every record has, shown first.</param>
/// <param name="Keywords">The record's keywords, shown last, as the list can be long; null for none.</param>
internal sealed record RecordPreviews(bool Covered, IReadOnlyList<ShownPreview> Shown, ShownPreview? Record = null, ShownPreview? Keywords = null);
