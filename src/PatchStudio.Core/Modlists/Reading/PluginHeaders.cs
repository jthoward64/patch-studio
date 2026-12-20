// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using F = Mutagen.Bethesda.Fallout4;
using S = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Modlists.Reading;

/// <summary>What a plugin's header says of it.</summary>
public static class PluginHeaders
{
    /// <returns>The header's description; null when it has none or the game is not one read here.</returns>
    public static string? Description(IModGetter plugin) => plugin switch
    {
        S.ISkyrimModGetter skyrim => skyrim.ModHeader.Description,
        F.IFallout4ModGetter fallout => fallout.ModHeader.Description,
        _ => null,
    };
}
