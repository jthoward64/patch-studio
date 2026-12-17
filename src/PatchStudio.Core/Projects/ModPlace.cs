// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Where a mod stands among those whose textures decide how a mesh looks.</summary>
public enum ModPlace
{
    /// <summary>Right above the other mod, so it wins over it.</summary>
    Above,

    /// <summary>Right below the other mod, so it loses to it.</summary>
    Below,

    /// <summary>It decides nothing.</summary>
    Ignored,
}
