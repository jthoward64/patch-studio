// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Amethyst;

namespace PatchStudio.Core.Modlists.Discovery;

/// <summary>Finds the modlists already on this machine: game installs, Vortex deployments, MO2 instances and Amethyst profiles.</summary>
public static class ModlistDiscovery
{
    public static IReadOnlyList<Modlist> Find()
    {
        var installs = GameInstalls.Find();
        return
        [
            .. GameInstallDiscovery.Find(installs)
                .Concat(Mo2Discovery.Find(LocalAppData(installs)))
                .Concat(AmethystDiscovery.Find(AmethystConfig.ConfigDirectories()))
                .DistinctBy(m => m.Id),
        ];
    }

    // on Windows the user's own; elsewhere every Proton prefix in the libraries games were found in
    private static IEnumerable<string> LocalAppData(IEnumerable<GameInstall> installs) =>
        OperatingSystem.IsWindows()
            ? [Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)]
            : installs
                .Select(i => i.CompatDataDirectory)
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .Where(Directory.Exists)
                .SelectMany(Directory.EnumerateDirectories)
                .Select(prefix => Path.Combine(prefix, "pfx", "drive_c", "users", "steamuser", "AppData", "Local"));
}
