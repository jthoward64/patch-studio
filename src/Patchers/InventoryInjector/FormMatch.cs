// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary><c>FormIDParser</c>: a <c>Plugin|0xID</c> form, compared with the entry's record.</summary>
internal sealed record FormMatch(FormKey? Form) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => Form == entry.FormKey;
}
