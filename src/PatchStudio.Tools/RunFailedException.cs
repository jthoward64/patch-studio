// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A run of a program for a layer that gave nothing or stopped; each program says why with one of its own.</summary>
public abstract class RunFailedException : Exception
{
    protected RunFailedException()
    {
    }

    protected RunFailedException(string message)
        : base(message)
    {
    }

    protected RunFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="message">What failed.</param>
    /// <param name="said">What the program or the system said of it; empty for nothing.</param>
    protected RunFailedException(string message, string said)
        : base(message) => Said = said;

    /// <param name="message">What failed.</param>
    /// <param name="tool">What the program failed with.</param>
    protected RunFailedException(string message, ToolFailedException tool)
        : base(message, tool) => Said = tool.Message;

    /// <summary>What the program or the system said of it; empty for nothing.</summary>
    public string Said { get; } = "";
}
