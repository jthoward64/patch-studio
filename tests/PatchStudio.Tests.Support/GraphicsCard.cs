// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>Whether this computer draws with a graphics card, for the tests that make Skyrim's LOD.</summary>
public static class GraphicsCard
{
    /// <summary>Why such a test is skipped.</summary>
    public const string Missing = "PATCHSTUDIO_NO_GRAPHICS says that there is no graphics card, without which each of these takes minutes";

    /// <summary>Whether it does: it is taken to unless <c>PATCHSTUDIO_NO_GRAPHICS</c> says otherwise.</summary>
    public static bool Works => Environment.GetEnvironmentVariable("PATCHSTUDIO_NO_GRAPHICS") is not "1";
}
