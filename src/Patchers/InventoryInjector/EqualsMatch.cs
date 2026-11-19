// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary><c>MatchProperty</c>: Scaleform equality, where null also matches undefined.</summary>
internal sealed record EqualsMatch(object? Expected) : IMatch
{
    public bool Match(InventoryEntry entry, string member)
    {
        if (!entry.Members.TryGetValue(member, out var value))
        {
            return Expected is Undefined;
        }
        return value is null ? Expected is null or Undefined : Equals(value, Expected);
    }
}
