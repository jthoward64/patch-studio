// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Something done in a window of a running program.</summary>
public sealed record ToolAction
{
    private ToolAction(string line) => Line = line;

    /// <summary>As the helper reads it.</summary>
    internal string Line { get; }

    /// <summary>Presses a button.</summary>
    public static ToolAction Press(ToolControl button)
    {
        ArgumentNullException.ThrowIfNull(button);
        return new($"press\t{button.Id}");
    }

    /// <summary>Turns an item of a list of checks round.</summary>
    /// <param name="list">The list, whose text has an item a line.</param>
    /// <param name="item">Which one, from 0.</param>
    public static ToolAction Check(ToolControl list, int item)
    {
        ArgumentNullException.ThrowIfNull(list);
        return new(FormattableString.Invariant($"check\t{list.Id}\t{item}"));
    }

    /// <summary>Closes a window as its user would, after a moment for what it still has to write.</summary>
    public static ToolAction Close(ToolWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return new($"close\t{window.Itself.Id}");
    }
}
