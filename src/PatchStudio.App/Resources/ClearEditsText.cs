// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.ViewModels;

namespace PatchStudio.Resources;

internal static class ClearEditsText
{
    /// <returns>Why Clear Edits has nothing to clear; null when it has.</returns>
    public static string? Nothing(ClearedEdits cleared) =>
        cleared.Taken.Count > 0 ? null
        : cleared.Kept.Count > 0 ? Formats.Format(Formats.RecordsClearEditsRunOnly, Layers(cleared))
        : Strings.RecordsClearEditsNone;

    /// <returns>Whether to clear what can be while layers made by a run keep their Edits; null when none do.</returns>
    public static Confirmation? Keeping(ClearedEdits cleared) =>
        cleared.Kept.Count == 0 ? null : new Confirmation(Strings.RecordsClearEdits, Formats.Format(Formats.RecordsClearEditsKept, Layers(cleared)), Strings.RecordsClearEditsConfirm);

    private static string Layers(ClearedEdits cleared) => Punctuation.List(cleared.Kept.Select(l => l.Name));
}
