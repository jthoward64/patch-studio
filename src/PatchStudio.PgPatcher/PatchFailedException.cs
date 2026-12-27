// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.PgPatcher;

/// <summary>A run of PGPatcher that gave nothing; the mod and the layer are as they were.</summary>
public sealed class PatchFailedException : RunFailedException
{
    public PatchFailedException()
    {
    }

    public PatchFailedException(string message)
        : base(message)
    {
    }

    public PatchFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="failure">Why.</param>
    /// <param name="said">What PGPatcher said of it; empty for nothing.</param>
    public PatchFailedException(PatchFailure failure, string said = "")
        : base($"{failure}: {said}", said) => Failure = failure;

    /// <param name="failure">Why.</param>
    /// <param name="tool">What PGPatcher failed with.</param>
    public PatchFailedException(PatchFailure failure, ToolFailedException tool)
        : base($"{failure}: {tool.Message}", tool) => Failure = failure;

    /// <summary>Why.</summary>
    public PatchFailure Failure { get; }
}
