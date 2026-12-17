// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.Modlists;

/// <summary>Folders PatchStudio exports into carry a marker naming the project and listing what it wrote, so a later export replaces and removes only those files.</summary>
/// <remarks>Only listed files are ever removed, and paths compare without case, so a file just written is never taken for a stale one.</remarks>
public static partial class ExportedMods
{
    public const string Marker = ".patchstudio-export";

    public static bool IsExport(string folder) => File.Exists(Path.Combine(folder, Marker));

    /// <summary>Whether the folder holds anything but a mod manager's own notes on it and no export marker, so its files are someone else's.</summary>
    public static bool Foreign(string folder) =>
        Directory.Exists(folder) && !IsExport(folder)
        && Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Any(f => !Leftover(f) && !ModManagers.ManagerFiles.Bookkeeping(folder, f));

    /// <summary>Where a file is written before it is renamed over its target: beside it, hidden, and named so <see cref="Leftover"/> knows it.</summary>
    public static string Partial(string target) => Path.Combine(Path.GetDirectoryName(target)!, $".{Path.GetFileName(target)}.{Guid.NewGuid():N}.partial");

    /// <summary>Whether a file is one <see cref="Partial"/> named that a stopped export left, which no export lists and the next removes.</summary>
    public static bool Leftover(string path) => PartialName().IsMatch(Path.GetFileName(path));

    /// <summary>Removes what stopped exports left in the folder.</summary>
    public static void Sweep(string folder)
    {
        if (Directory.Exists(folder))
        {
            foreach (var leftover in Directory.EnumerateFiles(folder, "*.partial", SearchOption.AllDirectories).Where(Leftover).ToList())
            {
                File.Delete(leftover);
            }
        }
    }

    [GeneratedRegex("^\\..+\\.[0-9a-f]{32}\\.partial$")]
    private static partial Regex PartialName();

    /// <summary>The files the last export to the folder wrote, relative to it.</summary>
    public static IReadOnlySet<string> Listed(string folder) => ExportedFolder.Read(folder).Files;

    /// <summary>The project last exported to the folder; null when none was.</summary>
    public static Guid? ProjectOf(string folder) =>
        IsExport(folder) && Untrusted.Try(() => File.ReadLines(Path.Combine(folder, Marker)).FirstOrDefault()) is { } first ? Export.ProjectStamp.Read(first) : null;

    internal static string Normal(string path) => path.Trim().Replace('\\', '/');

    /// <summary>Whether a path relative to a folder, with forward slashes, stays inside it.</summary>
    internal static bool Inside(string path) => !Path.IsPathRooted(path) && !path.Split('/').Contains("..");
}
