// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>A build that stopped; what it had put into the mod by then stays.</summary>
public sealed class BuildFailedException : RunFailedException
{
    public BuildFailedException()
    {
    }

    public BuildFailedException(string message)
        : base(message)
    {
    }

    public BuildFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="failure">Why.</param>
    /// <param name="said">What the system said of it; empty for nothing.</param>
    public BuildFailedException(BuildFailure failure, string said)
        : base($"{failure}: {said}", said) => Failure = failure;

    /// <param name="failure">Why.</param>
    /// <param name="tool">What the helper failed with.</param>
    public BuildFailedException(BuildFailure failure, ToolFailedException tool)
        : base($"{failure}: {tool.Message}", tool) => Failure = failure;

    /// <summary>Why.</summary>
    public BuildFailure Failure { get; }
}
