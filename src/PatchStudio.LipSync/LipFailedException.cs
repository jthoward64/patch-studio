// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.LipSync;

/// <summary>Making lip data that stopped; what was in the mod by then stays.</summary>
public sealed class LipFailedException : Exception
{
    public LipFailedException()
    {
    }

    public LipFailedException(string message)
        : base(message)
    {
    }

    public LipFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="failure">Why.</param>
    /// <param name="said">What the system said of it; empty for nothing.</param>
    public LipFailedException(LipFailure failure, string said = "")
        : base($"{failure}: {said}") => (Failure, Said) = (failure, said);

    /// <summary>Why.</summary>
    public LipFailure Failure { get; }

    /// <summary>What the system said of it; empty for nothing.</summary>
    public string Said { get; } = "";
}
