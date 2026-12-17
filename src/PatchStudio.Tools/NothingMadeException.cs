// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A program ended well without writing anything.</summary>
public sealed class NothingMadeException : ToolFailedException
{
    public NothingMadeException()
        : base("it wrote nothing")
    {
    }

    public NothingMadeException(string message)
        : base(message)
    {
    }

    public NothingMadeException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <inheritdoc/>
    public NothingMadeException(string message, string output)
        : base(message, output)
    {
    }
}
