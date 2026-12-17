// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Tools;

/// <summary>Writes the game's settings files for a program under the names it looks for, the game's defaults standing in for the user's.</summary>
public static class ProgramIni
{
    /// <param name="source">The modlist.</param>
    /// <param name="folder">Where they go.</param>
    public static void Write(DataSource source, string folder)
    {
        ArgumentNullException.ThrowIfNull(source);
        var name = source.Release.ToCategory() == GameCategory.Fallout4 ? "Fallout4" : "Skyrim";
        var files = source.IniFiles.Where(File.Exists).ToList();
        foreach (var file in files.Where(f => Path.GetFileName(f).EndsWith("_Default.ini", StringComparison.OrdinalIgnoreCase)))
        {
            File.Copy(file, Path.Combine(folder, $"{name}.ini"), overwrite: true);
        }
        foreach (var file in files.Where(f => !Path.GetFileName(f).EndsWith("_Default.ini", StringComparison.OrdinalIgnoreCase)))
        {
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file).EndsWith("Custom.ini", StringComparison.OrdinalIgnoreCase) ? $"{name}Custom.ini" : $"{name}.ini"), overwrite: true);
            if (Path.Combine(Path.GetDirectoryName(file)!, $"{name}Prefs.ini") is var screen && File.Exists(screen))
            {
                File.Copy(screen, Path.Combine(folder, $"{name}Prefs.ini"), overwrite: true);
            }
        }
        foreach (var missing in new[] { $"{name}.ini", $"{name}Prefs.ini" }.Select(n => Path.Combine(folder, n)).Where(f => !File.Exists(f)))
        {
            File.WriteAllText(missing, "");
        }
    }
}
