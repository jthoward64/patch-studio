// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A window of a running program with the controls in it that can be seen.</summary>
public sealed record ToolWindow(ToolControl Itself, IReadOnlyList<ToolControl> Controls)
{
    /// <summary>The button of that text that can be pressed; null when there is none.</summary>
    public ToolControl? Button(string text) => Controls.FirstOrDefault(c => c.IsButton && c.Enabled && c.Text == text);
}
