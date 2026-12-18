// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>A kind of message TexGen, DynDOLOD or xLODGen writes, which DynDOLOD's site explains.</summary>
public enum LodMessageKind
{
    /// <summary>A plugin holds a reference flagged deleted.</summary>
    DeletedReference,

    /// <summary>A record uses one that is in no plugin loaded.</summary>
    UnresolvedFormId,

    /// <summary>A large reference was moved to another cell.</summary>
    MovedLargeReference,
}
