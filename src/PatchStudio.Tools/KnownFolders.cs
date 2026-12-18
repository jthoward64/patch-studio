// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Windows' known folders, such as Documents, as the registry names them.</summary>
internal static class KnownFolders
{
    /// <summary>Where a known folder lands once the user folder is moved, from its unexpanded name in the user's shell folders; null when it stays where it is.</summary>
    /// <param name="named">Its unexpanded name; null for none.</param>
    /// <param name="profile">The user folder programs are given.</param>
    /// <param name="usual">Its place in a user folder.</param>
    public static string? Following(string? named, string profile, string usual)
    {
        const string User = "%USERPROFILE%";
        return named is null ? $@"{profile}\{usual}"
            : named.StartsWith(User, StringComparison.OrdinalIgnoreCase) ? profile + named[User.Length..]
            : null;
    }
}
