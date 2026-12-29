// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.DynDolod;

/// <summary>lodlite's SKSE plugin, which shows in game what is not in the game's own files for far away.</summary>
public static class LodlitePlugin
{
    private const string File = "lodlite.dll";

    /// <summary>The version that reads what is made here.</summary>
    public static Version Wanted { get; } =
        Version.Parse(typeof(LodlitePlugin).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "lodlitePlugin").Value!);

    /// <summary>The version a modlist has; null when it has none, and 0.0 when it does not tell.</summary>
    public static Version? In(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return ExtenderPluginReader.Of(data).FirstOrDefault(p => p.Name.Equals(File, StringComparison.OrdinalIgnoreCase)) is not { } plugin ? null
            : plugin.VersionData?.Plugin is { } version ? new(version.Major, version.Minor, version.Build)
            : new();
    }
}
