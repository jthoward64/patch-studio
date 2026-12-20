// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>Why an imported face is left out, or taken with less than the tool gave.</summary>
public enum NpcImportProblem
{
    /// <summary>The NPC is in no plugin of the load order; left out.</summary>
    NoNpc,

    /// <summary>No plugin named, or of the mods named, has a face of its own for the NPC; left out.</summary>
    NoFace,

    /// <summary>No mod named has the face's FaceGen; taken with the plugin's FaceGen.</summary>
    NoFaceGen,
}
