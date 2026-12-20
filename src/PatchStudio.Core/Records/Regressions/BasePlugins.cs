// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>The plugins whose values count as the base game's: its own plugins and the unofficial patches built into it, as PJM's previs checker takes them.</summary>
internal static class BasePlugins
{
    private static readonly ModKey[] SkyrimPatches = [ModKey.FromFileName("Unofficial Skyrim Special Edition Patch.esp")];

    private static readonly ModKey[] Fallout4Patches = [ModKey.FromFileName("Unofficial Fallout 4 Patch.esp"), ModKey.FromFileName("PRP.esp"), ModKey.FromFileName("PPF.esm")];

    public static IReadOnlySet<ModKey> Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        IEnumerable<ModKey> patches = data.Source.Release.ToCategory() switch
        {
            GameCategory.Skyrim => SkyrimPatches,
            GameCategory.Fallout4 => Fallout4Patches,
            _ => [],
        };
        return data.LoadOrder.Official.Concat(patches).ToHashSet();
    }
}
