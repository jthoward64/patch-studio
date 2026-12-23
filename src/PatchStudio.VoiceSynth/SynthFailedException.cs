// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VoiceSynth;

/// <summary>Making voice files that stopped; what was in the mod by then stays.</summary>
public sealed class SynthFailedException : Exception
{
    public SynthFailedException()
    {
    }

    public SynthFailedException(string message)
        : base(message)
    {
    }

    public SynthFailedException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="failure">Why.</param>
    /// <param name="said">What the system said of it; empty for nothing.</param>
    public SynthFailedException(SynthFailure failure, string said = "")
        : base($"{failure}: {said}") => (Failure, Said) = (failure, said);

    /// <summary>Why.</summary>
    public SynthFailure Failure { get; }

    /// <summary>What the system said of it; empty for nothing.</summary>
    public string Said { get; } = "";
}
