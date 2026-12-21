// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Health;

/// <summary>The Fallout 4 versions from which its files and script extender differ.</summary>
internal static class Fallout4Versions
{
    public static Version NextGen { get; } = new(1, 10, 980);

    public static Version Anniversary { get; } = new(1, 11, 137);
}
