// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary><c>KeywordsProperty</c>: the entry's keywords object has a member of this name.</summary>
internal sealed record KeywordMatch(string Keyword) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => member == "keywords" && entry.Keywords.Contains(Keyword);
}
