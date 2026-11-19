// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>A form ID given as a number: a runtime ID, which depends on the load order's indices.</summary>
internal sealed record RuntimeIdMatch(double Id) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => false;
}
