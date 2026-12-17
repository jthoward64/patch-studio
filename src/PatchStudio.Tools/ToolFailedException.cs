// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A tool did not run, or not to the end.</summary>
public class ToolFailedException : Exception
{
    public ToolFailedException()
    {
    }

    public ToolFailedException(string message)
        : base(message)
    {
    }

    public ToolFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="message">What failed.</param>
    /// <param name="output">What the tool printed.</param>
    public ToolFailedException(string message, string output)
        : base(message) => Output = output;

    /// <summary>What the tool printed.</summary>
    public string Output { get; } = "";
}
