// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>The object bounds keys several folders take.</summary>
internal static class Bounds
{
    public static readonly string[] Keys = ["minX", "minY", "minZ", "maxX", "maxY", "maxZ"];

    public static readonly string[] AlternateTextures = ["alternateTexturesToRemove", "alternateTexturesToAdd"];
}
