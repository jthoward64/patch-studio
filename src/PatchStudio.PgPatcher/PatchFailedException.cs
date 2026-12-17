// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.PgPatcher;

/// <summary>A run of PGPatcher that gave nothing; the mod and the layer are as they were.</summary>
public sealed class PatchFailedException : Exception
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
        : base($"{failure}: {said}") => (Failure, Said) = (failure, said);

    /// <summary>Why.</summary>
    public PatchFailure Failure { get; }

    /// <summary>What PGPatcher said of it; empty for nothing.</summary>
    public string Said { get; } = "";
}
