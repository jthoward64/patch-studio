// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>What keeps the game from using files built for a cell.</summary>
[Flags]
public enum PrevisLimits
{
    None = 0,

    /// <summary>Its record is flagged No Previs, so the game loads no tome for it.</summary>
    NoPrevis = 1,

    /// <summary>A light plugin adds it. Its files are named with the plugin's light slot, which differs between load orders.</summary>
    Light = 2,
}
