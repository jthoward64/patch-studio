// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Composes a name with the tags Edits add to it.</summary>
public static class NameTags
{
    /// <summary>Joins the parts of a tagged name.</summary>
    /// <param name="name">The record's name, if it has one.</param>
    /// <param name="prefixes">Tags before it, in order.</param>
    /// <param name="suffixes">Tags after it, in order.</param>
    /// <returns>The name with prefixes before it and suffixes after it, separated by spaces.</returns>
    public static string? Compose(string? name, IEnumerable<string> prefixes, IEnumerable<string> suffixes)
    {
        var parts = prefixes.Concat(name is null ? [] : [name]).Concat(suffixes).ToList();
        return parts.Count == 0 ? null : string.Join(' ', parts);
    }
}
