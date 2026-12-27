// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.Pandora;

/// <summary>A run gave nothing.</summary>
public sealed class BehaviorFailedException : RunFailedException
{
    public BehaviorFailedException()
    {
    }

    /// <param name="said">What Pandora said of it; empty for nothing.</param>
    public BehaviorFailedException(string said)
        : base(said, said)
    {
    }

    /// <param name="tool">What its helper failed with.</param>
    public BehaviorFailedException(ToolFailedException tool)
        : base(tool?.Message ?? "", tool!)
    {
    }

    public BehaviorFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
