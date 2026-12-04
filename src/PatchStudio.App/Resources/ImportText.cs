// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>What taking rules in came to, in words.</summary>
internal static class ImportText
{
    /// <returns>The text, followed by how many rules were left out for matching no record when any were.</returns>
    public static string WithUnmatched(string said, int unmatched) => unmatched == 0 ? said : Formats.Format(Formats.ImportUnmatched, said, unmatched);
}
