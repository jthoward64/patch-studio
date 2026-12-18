// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>How a tool's settings window was left.</summary>
/// <param name="adding">Whether the settings are for a new layer, which can be built as it is added.</param>
internal sealed class SaveChoice(bool adding)
{
    /// <summary>Whether the settings are for a new layer.</summary>
    public bool Adding => adding;

    /// <summary>Whether the new layer is built once added.</summary>
    public bool Build { get; set; }
}
