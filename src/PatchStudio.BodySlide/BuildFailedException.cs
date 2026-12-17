// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>A build that stopped; what it had put into the mod by then stays.</summary>
public sealed class BuildFailedException : Exception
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
    /// <param name="said">What BodySlide or the system said of it; empty for nothing.</param>
    public BuildFailedException(BuildFailure failure, string said)
        : base($"{failure}: {said}") => (Failure, Said) = (failure, said);

    /// <summary>Why.</summary>
    public BuildFailure Failure { get; }

    /// <summary>What BodySlide or the system said of it; empty for nothing.</summary>
    public string Said { get; } = "";
}
