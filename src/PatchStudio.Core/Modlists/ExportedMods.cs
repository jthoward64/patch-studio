// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.Modlists;

/// <summary>Folders PatchStudio exports into carry a marker listing what it wrote; a mod folder with one is never read as part of a modlist.</summary>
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
    public static IReadOnlySet<string> Listed(string folder)
    {
        var marker = Path.Combine(folder, Marker);
        return File.Exists(marker)
            ? File.ReadAllLines(marker).Select(Normal).Where(f => f.Length > 0 && Inside(f)).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [with(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Lists what an export wrote; when it is complete, deletes what the last export wrote and this one did not.</summary>
    /// <param name="folder">The export's folder.</param>
    /// <param name="written">Paths relative to it.</param>
    /// <param name="complete">Every writer wrote; when one failed, its earlier files are kept and stay listed.</param>
    public static void Record(string folder, IEnumerable<string> written, bool complete)
    {
        var listed = Listed(folder);
        var kept = written.Select(Normal).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var earlier in listed.Where(f => !kept.Contains(f)))
        {
            var path = Path.Combine(folder, earlier);
            if (complete)
            {
                File.Delete(path);
            }
            else if (File.Exists(path))
            {
                kept.Add(earlier);
            }
        }
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, Marker), kept.Order(StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Whether the last export to the folder wrote the file at a path relative to it.</summary>
    public static bool Wrote(string folder, string relative) => Listed(folder).Contains(Normal(relative));

    /// <summary>Removes a file or folder the last export wrote at the path, so a file can replace a folder or the reverse.</summary>
    /// <returns>False when something no export wrote is in the way.</returns>
    public static bool ClearWay(string folder, string relative)
    {
        var path = Path.Combine(folder, relative);
        var listed = Listed(folder);
        if (File.Exists(path))
        {
            if (!Wrote(folder, relative))
            {
                return false;
            }
            File.Delete(path);
        }
        else if (Directory.Exists(path))
        {
            if (!Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).All(f => listed.Contains(Normal(Path.GetRelativePath(folder, f)))))
            {
                return false;
            }
            Directory.Delete(path, recursive: true);
        }
        return true;
    }

    private static string Normal(string path) => path.Trim().Replace('\\', '/');

    /// <summary>Whether a path relative to a folder, with forward slashes, stays inside it.</summary>
    internal static bool Inside(string path) => !Path.IsPathRooted(path) && !path.Split('/').Contains("..");
}
