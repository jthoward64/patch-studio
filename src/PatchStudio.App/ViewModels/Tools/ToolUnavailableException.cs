// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>A tool cannot be started, for a reason told in the user's language.</summary>
internal sealed class ToolUnavailableException : Exception
{
    public ToolUnavailableException()
    {
    }

    public ToolUnavailableException(string message)
        : base(message)
    {
    }

    public ToolUnavailableException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
