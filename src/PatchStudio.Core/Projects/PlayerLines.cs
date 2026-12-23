// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Which of the player's voices an xVASynth layer makes lines for.</summary>
[Flags]
public enum PlayerLines
{
    None = 0,
    Female = 1,
    Male = 2,
    Both = Female | Male,
}
