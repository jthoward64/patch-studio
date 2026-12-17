// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>What becomes of a plugin a program wrote.</summary>
public enum PluginUse
{
    /// <summary>It stays a file of the layer, as it is.</summary>
    File,

    /// <summary>What it changes becomes the layer's Edits, and goes into the project's own plugin.</summary>
    Records,
}
