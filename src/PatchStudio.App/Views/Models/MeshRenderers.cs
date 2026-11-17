// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Aura3D.Avalonia;

namespace PatchStudio.Views.Models;

internal static class MeshRenderers
{
    /// <summary>The renderer behind a 3D view.</summary>
    public static IMeshRenderer For(Aura3DView view) => new AuraMeshRenderer(view);
}
