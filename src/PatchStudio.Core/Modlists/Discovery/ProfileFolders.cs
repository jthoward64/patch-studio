// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Discovery;

internal static class ProfileFolders
{
    /// <returns>The names of the mod manager profiles in the folder: those with a <c>modlist.txt</c>.</returns>
    public static IEnumerable<string> In(string profilesDirectory) =>
        Directory.Exists(profilesDirectory)
            ? Directory.EnumerateDirectories(profilesDirectory)
                .Where(p => File.Exists(Path.Combine(p, "modlist.txt")))
                .Select(p => Path.GetFileName(p))
                .Order(StringComparer.OrdinalIgnoreCase)
            : [];
}
