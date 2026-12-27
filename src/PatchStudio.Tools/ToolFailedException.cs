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

    /// <param name="failure">Why.</param>
    /// <param name="output">What the tool printed.</param>
    /// <param name="named">What <paramref name="failure"/> says is named, in that order.</param>
    public ToolFailedException(ToolFailure failure, string output, params IReadOnlyList<string> named)
        : base($"{failure}: {string.Join(", ", named)}") => (Failure, Output, Named) = (failure, output, named);

    /// <param name="failure">Why.</param>
    /// <param name="cause">What the system said of it, which the message is.</param>
    /// <param name="named">What <paramref name="failure"/> says is named, in that order.</param>
    public ToolFailedException(ToolFailure failure, Exception cause, params IReadOnlyList<string> named)
        : base(cause?.Message, cause) => (Failure, Named) = (failure, named);

    /// <summary>Why.</summary>
    public ToolFailure Failure { get; }

    /// <summary>What <see cref="Failure"/> says is named, in that order.</summary>
    public IReadOnlyList<string> Named { get; } = [];

    /// <summary>What the tool printed.</summary>
    public string Output { get; } = "";
}
