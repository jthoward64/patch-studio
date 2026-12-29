// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>Why a run of DynDOLOD or xLODGen gave nothing.</summary>
public enum LodFailure
{
    /// <summary>Wine is not installed.</summary>
    NoWine,

    /// <summary>TexGen is not beside DynDOLOD.</summary>
    NoTexGen,

    /// <summary>Another PatchStudio runs it.</summary>
    Running,

    /// <summary>It ended or stood still without being done.</summary>
    Stopped,

    /// <summary>It crashed.</summary>
    Crashed,

    /// <summary>The save it is to follow is gone.</summary>
    NoSave,

    /// <summary>There is no graphics card it can draw with.</summary>
    NoGraphics,

    /// <summary>The drive is full.</summary>
    NoRoom,
}
