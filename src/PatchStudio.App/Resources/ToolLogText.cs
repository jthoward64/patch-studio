// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using PatchStudio.Tools;

namespace PatchStudio.Resources;

/// <summary>A run's log as it is shown: its own folders by short names.</summary>
internal static class ToolLogText
{
    private static readonly ConcurrentDictionary<string, Regex> Folders = new(StringComparer.Ordinal);

    public static string Name(ToolFolder kind) => kind switch
    {
        ToolFolder.Data => Strings.ToolFolderData,
        ToolFolder.Program => Strings.ToolFolderProgram,
        ToolFolder.Settings => Strings.ToolFolderSettings,
        ToolFolder.Output => Strings.ToolFolderOutput,
        _ => Strings.ToolFolderTemp,
    };

    /// <summary>A line with each of the folders in it by its short name, the longest first so one inside another is named as itself.</summary>
    public static string Short(string line, IReadOnlyList<(string Folder, ToolFolder Kind)> folders)
    {
        foreach (var (folder, kind) in folders.OrderByDescending(f => f.Folder.Length))
        {
            line = Of(folder).Replace(line, Name(kind));
        }
        return line;
    }

    /// <summary>Each short name with the folder it stands for, one a line.</summary>
    public static string Legend(IReadOnlyList<(string Folder, ToolFolder Kind)> folders) =>
        string.Join("\n", folders.OrderBy(f => f.Kind).Select(f => $"{Name(f.Kind)}  {f.Folder}"));

    // either slash, any case, and only where the folder's name ends
    private static Regex Of(string folder) => Folders.GetOrAdd(folder, f => new Regex(
        string.Concat(f.Select(c => c is '\\' or '/' ? @"[\\/]" : Regex.Escape(c.ToString()))) + @"(?=$|[\\/\s""'<>|,;:()\[\]])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
}
