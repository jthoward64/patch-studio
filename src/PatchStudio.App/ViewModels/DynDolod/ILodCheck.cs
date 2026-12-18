// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Looks at what a DynDOLOD run would see to say how one of its options should be.</summary>
internal interface ILodCheck
{
    /// <summary>The option of the preset its switch sets.</summary>
    string Option { get; }

    /// <summary>What it found; null when it has nothing to say.</summary>
    /// <param name="session">The project.</param>
    /// <param name="layer">The DynDOLOD layer; null for a new one.</param>
    /// <remarks>Reads the modlist; not for the UI thread.</remarks>
    SwitchHint? Of(ProjectSession session, string? layer);
}
