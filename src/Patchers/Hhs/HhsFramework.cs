// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Hhs;

/// <summary>Fallout 4's High Heels System, as its patcher, writer and runtime layer name it.</summary>
internal static class HhsFramework
{
    public const string Dll = "HHS.dll";

    /// <summary>The folder of its height files and JSON files, relative to the data folder (externals.h DirF4SE).</summary>
    public const string Folder = "F4SE/Plugins/HHS";

    public static FrameworkIdentity Identity { get; } = new("hhs", "High Heels System (HHS)");
}
