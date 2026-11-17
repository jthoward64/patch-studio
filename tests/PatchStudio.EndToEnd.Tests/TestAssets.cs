// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The meshes vendored under <c>tests/assets</c>, credited in its <c>CREDITS.md</c>.</summary>
internal static class TestAssets
{
    /// <param name="relative">Under <c>tests/assets</c>, such as <c>skyrimse/bodies/cbbe/femalebody_1.nif</c>.</param>
    public static byte[] Read(string relative) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", relative));
}
