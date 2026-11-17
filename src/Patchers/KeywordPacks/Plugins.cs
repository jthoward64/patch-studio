// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.KeywordPacks;

internal static class Plugins
{
    public static IReadOnlySet<string> Of(params string[] names) => new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
}
