// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>What becomes of the windows of Windows programs.</summary>
public enum ProgramWindows
{
    /// <summary>They are there for <see cref="WindowedProgram"/>, and drawn nowhere.</summary>
    Undrawn,

    /// <summary>They are drawn on the display the program is run on.</summary>
    Drawn,
}
