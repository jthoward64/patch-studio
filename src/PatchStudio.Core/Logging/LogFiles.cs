// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Core.Logging;

/// <summary>One log file per run, the newest few kept, with <see cref="Latest"/> linking to the current one; on when <c>PATCHSTUDIO_LOG_FILE</c> is <c>1</c> or <c>true</c>.</summary>
public static class LogFiles
{
    public const string Variable = "PATCHSTUDIO_LOG_FILE";

    public const string Latest = "latest.log";

    public const int Kept = 10;

    /// <param name="value">The variable's value; null when it is not set.</param>
    public static bool Enabled(string? value) => value == "1" || (bool.TryParse(value, out var on) && on);

    /// <summary>Creates this run's file, deletes all but the newest <see cref="Kept"/> and points <see cref="Latest"/> at it.</summary>
    /// <returns>The file's writer, which the caller disposes, and its path.</returns>
    /// <exception cref="IOException">The file could not be created.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder cannot be written.</exception>
    public static (TextWriter Writer, string Path) Open(string folder, DateTime now, int processId)
    {
        Directory.CreateDirectory(folder);
        var name = string.Create(CultureInfo.InvariantCulture, $"{now:yyyy-MM-dd_HH-mm-ss}_{processId}.log");
        var path = Path.Combine(folder, name);
        var writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete));
        Prune(folder);
        Link(folder, name);
        return (writer, path);
    }

    private static void Prune(string folder)
    {
        var old = Directory.EnumerateFiles(folder, "*.log")
            .Where(f => Path.GetFileName(f) != Latest)
            .OrderDescending(StringComparer.Ordinal)
            .Skip(Kept);
        foreach (var file in old)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // held open by another run
            }
        }
    }

    private static void Link(string folder, string name)
    {
        var latest = Path.Combine(folder, Latest);
        try
        {
            File.Delete(latest);
            File.CreateSymbolicLink(latest, name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Windows without the symlink privilege, or another run linking at once
        }
    }
}
