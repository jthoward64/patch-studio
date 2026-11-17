// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.LoadOrder;

/// <summary>Why a plugin cannot load.</summary>
public enum PluginProblem
{
    /// <summary>No layer provides the plugin.</summary>
    Missing,

    /// <summary>The header could not be read.</summary>
    Unreadable,

    /// <summary>A master is not active earlier in the load order.</summary>
    MasterNotLoaded,
}
