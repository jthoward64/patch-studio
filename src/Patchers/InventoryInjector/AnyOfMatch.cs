// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

internal sealed record AnyOfMatch(IReadOnlyList<IMatch> Matches) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => Matches.Any(m => m.Match(entry, member));
}
