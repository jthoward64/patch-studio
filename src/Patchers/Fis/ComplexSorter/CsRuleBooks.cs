// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>The data folder's Complex Sorter rules, read once for each tag set asked for.</summary>
/// <param name="modlist">The modlist.</param>
/// <param name="loaded">Told of the book for the tag set the plugins choose once it is read.</param>
/// <param name="unread">Told of a file that fails to read, which is left out.</param>
internal sealed class CsRuleBooks(IModlistContext modlist, Action<CsRuleBook?> loaded, Action<string, Exception> unread)
{
    private readonly ConcurrentDictionary<string, Lazy<CsRuleBook?>> _books = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The rules tagging with the tag set the active plugins choose; null when the data folder has none.</summary>
    public CsRuleBook? Chosen => For(null);

    /// <param name="tagSet">The tag set, by canonical name; null for the one the active plugins choose.</param>
    /// <returns>Null when the data folder has no Complex Sorter rules.</returns>
    public CsRuleBook? For(string? tagSet) =>
        _books.GetOrAdd(tagSet ?? "", key => new(() => key.Length == 0 ? Told(CsRuleBook.Load(modlist, unread)) : CsRuleBook.Load(modlist, unread, key))).Value;

    private CsRuleBook? Told(CsRuleBook? book)
    {
        loaded(book);
        return book;
    }
}
