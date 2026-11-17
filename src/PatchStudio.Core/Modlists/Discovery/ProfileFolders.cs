// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Mo2;

namespace PatchStudio.Core.Modlists.Discovery;

/// <summary>The names of a mod manager's profiles: the folders with a <c>modlist.txt</c>.</summary>
public static class ProfileFolders
{
    /// <param name="instance">The instance's <c>ModOrganizer.ini</c>; none when it cannot be read.</param>
    public static IEnumerable<string> ForMo2(string instance) =>
        Untrusted.Try(() => Mo2Instance.Load(instance)) is { } loaded ? In(loaded.ProfilesDirectory) : [];

    /// <param name="stagingDirectory">Amethyst's staging folder for the game.</param>
    public static IEnumerable<string> ForAmethyst(string stagingDirectory) => In(Path.Combine(stagingDirectory, "profiles"));

    internal static IEnumerable<string> In(string profilesDirectory) =>
        Directory.Exists(profilesDirectory)
            ? Directory.EnumerateDirectories(profilesDirectory)
                .Where(p => File.Exists(Path.Combine(p, "modlist.txt")))
                .Select(p => Path.GetFileName(p))
                .Order(StringComparer.OrdinalIgnoreCase)
            : [];
}
