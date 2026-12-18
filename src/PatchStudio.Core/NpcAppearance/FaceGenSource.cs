// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.NpcAppearance;

/// <summary>Where an option's FaceGen comes from.</summary>
public enum FaceGenSource
{
    /// <summary>The mod of the option's plugin ships the NPC's FaceGen.</summary>
    Own,

    /// <summary>Another mod with no face plugin of its own for the NPC ships it, unconfirmed as made for this option.</summary>
    Pack,

    /// <summary>No mod ships FaceGen for the option.</summary>
    None,
}
