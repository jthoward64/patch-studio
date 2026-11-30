// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Models;

namespace PatchStudio.Views.Models;

/// <summary>Draws shapes in 3D; the panel knows only this, so the renderer behind it can be replaced.</summary>
internal interface IMeshRenderer
{
    /// <summary>Replaces what is drawn and frames the camera on it, back at the framing distance.</summary>
    void Show(IReadOnlyList<RenderPart> parts);

    /// <summary>The camera it reads and moves, drawn again as it changes.</summary>
    Orbit Orbit { set; }
}
