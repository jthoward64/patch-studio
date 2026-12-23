// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VoiceSynth;

/// <summary>Why voice files were not made.</summary>
public enum SynthFailure
{
    /// <summary>Wine is not installed.</summary>
    NoWine,

    /// <summary>Another PatchStudio runs xVASynth.</summary>
    Running,

    /// <summary>Something else listens on the port xVASynth is asked on, its own window most likely.</summary>
    PortTaken,

    /// <summary>xVASynth could not be started.</summary>
    DidNotStart,

    /// <summary>xVASynth was given many lines and made nothing of any.</summary>
    NothingMade,

    /// <summary>The drive is full.</summary>
    NoRoom,
}
