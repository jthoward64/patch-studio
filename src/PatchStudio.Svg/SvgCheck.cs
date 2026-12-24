// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Tools;

namespace PatchStudio.Svg;

/// <summary>Whether SVGs are drawn, with NanoSVG beside the app.</summary>
public static class SvgCheck
{
    /// <exception cref="ToolFailedException">They are not.</exception>
    public static void Run()
    {
        try
        {
            SvgPicture.Draw("""<svg width="1" height="1"/>"""u8);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or ProblemException)
        {
            throw new ToolFailedException(e.Message, e.Message);
        }
    }
}
