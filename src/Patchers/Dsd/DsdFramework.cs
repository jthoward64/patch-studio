// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Dsd;

/// <summary>Dynamic String Distributor, as its patcher, writer and runtime layer name it.</summary>
internal static class DsdFramework
{
    public const string Dll = "DynamicStringDistributor.dll";

    /// <summary>The folder of plugin-named folders of JSON files, relative to the data folder.</summary>
    public const string Folder = "SKSE/Plugins/DynamicStringDistributor";

    /// <summary>The folder read after every plugin's, whose strings win.</summary>
    public const string Overwrite = "overwrite";

    public const string Ini = "SKSE/Plugins/DynamicStringDistributor.ini";

    public static FrameworkIdentity Identity { get; } = new("dsd", "Dynamic String Distributor (DSD)");
}
