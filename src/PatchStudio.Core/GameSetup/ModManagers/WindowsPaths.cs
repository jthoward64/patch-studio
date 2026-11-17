// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>Maps paths written by Windows programs, such as Mod Organizer 2 under Wine or Proton, to host paths.</summary>
internal static class WindowsPaths
{
    /// <param name="path">A Windows path, or one already in host form.</param>
    /// <param name="winePrefix">Prefix whose <c>dosdevices</c> resolve drive letters; without one only Wine's default <c>z:</c> is known.</param>
    public static string ToHost(string path, string? winePrefix)
    {
        if (OperatingSystem.IsWindows())
        {
            return path;
        }
        var unix = path.Replace('\\', '/');
        if (unix.Length < 2 || unix[1] != ':' || !char.IsAsciiLetter(unix[0]))
        {
            return unix;
        }
        var drive = char.ToLowerInvariant(unix[0]);
        var rest = unix[2..].TrimStart('/');
        if (winePrefix is not null)
        {
            return Path.Combine(winePrefix, "dosdevices", drive + ":", rest);
        }
        if (drive == 'z')
        {
            return "/" + rest;
        }
        throw new ArgumentException($"Drive {drive}: needs a Wine prefix to resolve", nameof(path));
    }

    /// <summary>The nearest ancestor of <paramref name="path"/> that is a Wine prefix.</summary>
    public static string? FindWinePrefix(string path)
    {
        for (var dir = new DirectoryInfo(path); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "dosdevices")) && Directory.Exists(Path.Combine(dir.FullName, "drive_c")))
            {
                return dir.FullName;
            }
        }
        return null;
    }
}
