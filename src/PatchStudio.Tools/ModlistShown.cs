// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>What a run is shown as its data folder.</summary>
public enum ModlistShown
{
    /// <summary>No data folder.</summary>
    None,

    /// <summary>The modlist's files, and over them those of the project's enabled layers below. The project's own exported mod is left out, and what the
    /// layer it runs into holds from its last run.</summary>
    Below,

    /// <summary>The same, and over them what the layer it runs into holds from its last run, for a tool that updates it. What the run leaves of those
    /// files stays the layer's.</summary>
    BelowAndOwn,
}
