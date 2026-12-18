// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>How a tool's settings window opens and how it was left.</summary>
/// <param name="adding">Whether the settings are for a new layer, which can be built as it is added.</param>
/// <param name="highlight">The anchor key of the setting to bring into view and focus; none when null or when no setting carries it.</param>
internal sealed class SaveChoice(bool adding, string? highlight = null)
{
    /// <summary>Whether the settings are for a new layer.</summary>
    public bool Adding => adding;

    /// <summary>The anchor key of the setting to bring into view and focus.</summary>
    public string? Highlight => highlight;

    /// <summary>Whether the new layer is built once added.</summary>
    public bool Build { get; set; }
}
