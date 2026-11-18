// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using BCnEncoder.Shared.ImageFiles;

namespace PatchStudio.Core.Assets;

/// <summary>Which of a DDS file's mip levels to use.</summary>
internal static class DdsLevels
{
    /// <summary>The first mip level no wider or taller than asked, else the smallest.</summary>
    public static DdsMipMap Pick(DdsFile file, int maxSize)
    {
        var levels = file.Faces[0].MipMaps;
        return levels.FirstOrDefault(m => Math.Max(m.Width, m.Height) <= maxSize) ?? levels[^1];
    }
}
