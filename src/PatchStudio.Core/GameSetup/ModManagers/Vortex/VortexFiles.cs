// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Vortex;

/// <summary>Files Vortex keeps in the data folder for itself: folder tags, displaced game files and its manifests.</summary>
internal static class VortexFiles
{
    public static bool Contains(string dataPath)
    {
        var name = DataPath.FileName(dataPath);
        return name.Equals("__folder_managed_by_vortex", StringComparison.OrdinalIgnoreCase)
            || name.Equals(".__folder_managed_by_vortex", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".vortex_backup", StringComparison.OrdinalIgnoreCase)
            || (dataPath == name
                && name.StartsWith("vortex.deployment", StringComparison.OrdinalIgnoreCase)
                && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
    }
}
