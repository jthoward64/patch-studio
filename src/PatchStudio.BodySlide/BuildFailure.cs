// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>Why a whole build stopped.</summary>
public enum BuildFailure
{
    /// <summary>BodySlide ended before it built anything.</summary>
    DidNotStart,

    /// <summary>The drive is full.</summary>
    NoRoom,
}
