// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Voice;

/// <summary>What the frames of Fallout 4's lip data hold, which goes with the speaker's head.</summary>
internal enum LipLayout
{
    /// <summary>How strong each of <see cref="SpeechSounds.Names"/> is, then gestures: people's.</summary>
    Sounds,

    /// <summary>How strong each of 16 mouth shapes is: robots' with a mouth that moves.</summary>
    Shapes,

    /// <summary>Anything else, such as how bright a light is.</summary>
    Other,
}
