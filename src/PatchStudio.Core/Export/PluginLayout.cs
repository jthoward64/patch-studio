// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Export;

/// <summary>How a plugin export lays its records out over plugins.</summary>
/// <param name="Split">Spreads the overrides over as many plugins as keep each within <see cref="MasterLimit"/> masters.</param>
/// <param name="Light">Flags each plugin light where the records it creates fit a light plugin's range.</param>
/// <param name="SpreadNew">With <paramref name="Light"/>, spreads created records too many for one light plugin over several; otherwise one full plugin holds them.</param>
public sealed record PluginLayout(bool Split = false, bool Light = false, bool SpreadNew = false)
{
    /// <summary>The most masters a plugin can have.</summary>
    public const int MasterLimit = 254;

    /// <summary>One full plugin.</summary>
    public static PluginLayout One { get; } = new();
}

/// <summary>What a plugin export would need, for choosing its <see cref="PluginLayout"/>.</summary>
/// <param name="Masters">The masters one plugin holding every record would have.</param>
/// <param name="Plugins">How many plugins splitting by masters takes.</param>
/// <param name="NewRecords">The records the export creates.</param>
/// <param name="LightCapacity">How many records a light plugin can create; 0 when the game has none.</param>
public sealed record PluginShape(int Masters, int Plugins, int NewRecords, int LightCapacity)
{
    /// <summary>The masters the load order lacks. Config files name their forms harmlessly; a plugin missing a master does not load at all.</summary>
    public IReadOnlyList<ModKey> Missing { get; init; } = [];

    public bool OverMasters => Masters > PluginLayout.MasterLimit;

    public bool OverLight => NewRecords > LightCapacity;
}
