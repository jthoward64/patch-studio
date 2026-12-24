// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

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

    /// <param name="failure">Why.</param>
    /// <param name="tool">What the program failed with.</param>
    public LipFailedException(LipFailure failure, ToolFailedException tool)
        : base($"{failure}: {tool.Message}", tool) => (Failure, Said) = (failure, tool.Message);

    /// <summary>Why.</summary>
    public LipFailure Failure { get; }

    /// <summary>What the system said of it; empty for nothing.</summary>
    public string Said { get; } = "";
}
