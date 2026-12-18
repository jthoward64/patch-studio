// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Meta;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Health;

/// <summary>How many plugins of each kind the game loads, and the form IDs a light plugin may make.</summary>
internal static class PluginSlots
{
    // a full plugin's index is the form ID's top byte, below the light plugins' shared one
    public const int Full = (int)FormID.SmallMasterMarker;

    public const int Light = (int)(FormID.LightMasterIndexMask >> FormID.LightMasterIndexShift) + 1;

    public const uint LightHighest = FormID.SmallIdMask;

    /// <summary>The lowest form ID a light plugin with this header may make.</summary>
    public static uint LightLowest(GameRelease release, PluginHeader header)
    {
        var game = GameConstants.Get(release);
        return game.UseLowerRangeFormIDVersion is { } lower && header.Version >= lower ? 0 : game.DefaultHighRangeFormID;
    }
}
