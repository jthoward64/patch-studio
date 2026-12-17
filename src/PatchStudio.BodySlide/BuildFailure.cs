// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>Why a whole build stopped.</summary>
public enum BuildFailure
{
    /// <summary>The helper that builds did not start.</summary>
    DidNotStart,

    /// <summary>The drive is full.</summary>
    NoRoom,
}
