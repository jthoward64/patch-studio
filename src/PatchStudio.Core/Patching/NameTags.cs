// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

public static class NameTags
{
    /// <returns>The name with prefixes before it and suffixes after it, separated by spaces.</returns>
    public static string? Compose(string? name, IEnumerable<string> prefixes, IEnumerable<string> suffixes)
    {
        var parts = prefixes.Concat(name is null ? [] : [name]).Concat(suffixes).ToList();
        return parts.Count == 0 ? null : string.Join(' ', parts);
    }
}
