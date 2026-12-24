// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Assets;

/// <summary>The files icons are drawn from.</summary>
public static class IconAssets
{
    /// <summary>A SWF from the data folder, loose or archived; null when it lacks it.</summary>
    /// <exception cref="InvalidDataException">The file is not a SWF or does not parse.</exception>
    /// <exception cref="NotSupportedException">The SWF is LZMA-compressed.</exception>
    public static SwfMovie? Movie(ProjectSession session, string path)
    {
        ArgumentNullException.ThrowIfNull(session);
        using var stream = session.Modlist.ReadFile(path.Replace('\\', '/'));
        return stream is null ? null : SwfMovie.Read(stream);
    }

    /// <summary>An SVG's bytes from the data folder; null when it lacks it.</summary>
    public static byte[]? Svg(ProjectSession session, string path)
    {
        ArgumentNullException.ThrowIfNull(session);
        using var stream = session.Modlist.ReadFile(path.Replace('\\', '/'));
        if (stream is null)
        {
            return null;
        }
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }
}
