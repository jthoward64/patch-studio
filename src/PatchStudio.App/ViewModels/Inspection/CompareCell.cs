// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Inspection;

/// <summary>A field in one plugin or layer.</summary>
/// <param name="Text">Its value; null where unset.</param>
/// <param name="Changed">The plugin or layer changes it from the one before.</param>
/// <param name="Lost">It changes it, and a later one changes it again.</param>
internal sealed record CompareCell(string? Text, bool Changed, bool Lost);
