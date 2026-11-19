// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>A test on one entry member, as <c>Property.cpp</c> defines them.</summary>
internal interface IMatch
{
    bool Match(InventoryEntry entry, string member);
}
