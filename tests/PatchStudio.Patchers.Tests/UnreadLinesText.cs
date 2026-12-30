// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Tests;

internal static class UnreadLinesText
{
    /// <summary>Each reason with its lines after it, as <c>reason: path:line; path:line</c>.</summary>
    public static IEnumerable<string> Told(this IEnumerable<UnreadLines> problems) => problems.Select(p => $"{p.Text}: {string.Join("; ", p.Lines)}");
}
