// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

internal static class Fallout4Packs
{
    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new("Devious Devices", "DD_kw", ItemTypes.Armor, Plugins: Plugins.Of("Devious Devices.esm")),
    ];
}
