// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

internal sealed record RangeMatch(double? Min, double? Max) : IMatch
{
    public bool Match(InventoryEntry entry, string member) =>
        entry.Members.GetValueOrDefault(member) is double value && !(value < Min) && !(value > Max);
}
