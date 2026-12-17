// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Pandora;

/// <summary>A run gave nothing; the message is what Pandora said of it, empty for nothing.</summary>
public sealed class BehaviorFailedException : Exception
{
    public BehaviorFailedException()
    {
    }

    public BehaviorFailedException(string message)
        : base(message)
    {
    }

    public BehaviorFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
