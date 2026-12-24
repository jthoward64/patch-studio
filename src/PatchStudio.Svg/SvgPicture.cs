// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using PatchStudio.Core;
using PatchStudio.Core.Assets;

namespace PatchStudio.Svg;

/// <summary>An SVG drawn as Wheeler draws its icons, with NanoSVG: what that leaves out, such as text and masks, is left out here too.</summary>
/// <param name="Width">In pixels.</param>
/// <param name="Height">In pixels.</param>
/// <param name="Rgba">Four bytes a pixel, top row first, the colours not multiplied by the alpha.</param>
public sealed partial record SvgPicture(int Width, int Height, ReadOnlyMemory<byte> Rgba)
{
    /// <summary>The longer side of every picture, in pixels.</summary>
    public const int Size = 128;

    /// <param name="svg">The file's bytes.</param>
    /// <exception cref="ProblemException">It is no SVG with a size, or would take too long to draw.</exception>
    public static SvgPicture Draw(ReadOnlySpan<byte> svg)
    {
        byte[] text = [.. svg, 0];
        var rgba = new byte[Size * Size * 4];
        return DrawSvg(text, Size, rgba, out var width, out var height) == 0
            ? new(width, height, rgba.AsMemory(0, width * height * 4))
            : throw new ProblemException(new UnreadableFile(null, FileKind.Svg, FileFault.WrongFormat));
    }

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("patchstudio-svg", EntryPoint = "patchstudio_draw_svg")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static partial int DrawSvg([In, Out] byte[] text, int size, [Out] byte[] rgba, out int width, out int height);
}
