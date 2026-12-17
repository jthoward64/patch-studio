// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A window of a running program, or a control in one.</summary>
/// <param name="Id">Tells it from the others while it is there.</param>
/// <param name="Class">The kind of window, as the program names it.</param>
/// <param name="Enabled">Whether it can be used; a window is not while a dialog of it is open.</param>
/// <param name="Text">What it shows.</param>
public sealed record ToolControl(string Id, string Class, bool Enabled, string Text)
{
    /// <summary>Whether pressing it does something.</summary>
    public bool IsButton => Class is "Button" or "TButton";
}
