// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Modlists;

/// <summary>The <c>Edit Scripts</c> folder of the xEdit a mod manager runs for a game, read in any case.</summary>
/// <param name="root">The folder.</param>
public sealed class EditScriptsFolder(string root)
{
    private static readonly EnumerationOptions Everywhere = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };

    private readonly Lazy<Dictionary<string, string>> _files = new(() => Listed(root));

    /// <summary>The <c>Edit Scripts</c> folder of an xEdit in Amethyst's applications for a game; null when there is none.</summary>
    /// <param name="staging">Amethyst's staging folder for the game.</param>
    /// <param name="release">The game.</param>
    public static string? InAmethyst(string staging, GameRelease release)
    {
        var applications = Path.Combine(staging, "Applications");
        return Best(Directory.Exists(applications) ? Directory.EnumerateDirectories(applications).Select(d => (Path.GetFileName(d), d)) : [], release);
    }

    /// <summary>The <c>Edit Scripts</c> folder beside one of a mod manager's executables, such as Mod Organizer 2's; null when none has one.</summary>
    /// <param name="binaries">The executables' paths on this host.</param>
    /// <param name="release">The game.</param>
    public static string? Beside(IEnumerable<string> binaries, GameRelease release) =>
        Best(binaries.Select(b => (Path.GetFileNameWithoutExtension(b), Path.GetDirectoryName(b) ?? "")), release);

    // the game's own xEdit first, then the generic one, then any other, a 64-bit build as its name
    private static string? Best(IEnumerable<(string Name, string Folder)> candidates, GameRelease release) =>
        candidates
            .Where(c => c.Folder.Length > 0 && Directory.Exists(Path.Combine(c.Folder, "Edit Scripts")))
            .OrderBy(c => Rank(c.Name.EndsWith("64", StringComparison.Ordinal) ? c.Name[..^2] : c.Name, release))
            .ThenBy(c => c.Folder, StringComparer.Ordinal)
            .Select(c => Path.Combine(c.Folder, "Edit Scripts"))
            .FirstOrDefault();

    /// <summary>Paths of its files under a folder, relative to it, at any depth.</summary>
    /// <param name="folder">Relative to it, either separator, any case; empty for all of it.</param>
    public IEnumerable<string> Under(string folder)
    {
        var prefix = folder.Replace('\\', '/').Trim('/') is { Length: > 0 } f ? f + "/" : "";
        return _files.Value.Keys.Where(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    /// <returns>The file; null when there is none.</returns>
    public Stream? Open(string path)
    {
        if (!_files.Value.TryGetValue(path.Replace('\\', '/'), out var file))
        {
            return null;
        }
        try
        {
            return File.OpenRead(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // a folder it cannot read is passed over, and of names differing only in case the first found is kept
    private static Dictionary<string, string> Listed(string root)
    {
        Dictionary<string, string> files = [with(StringComparer.OrdinalIgnoreCase)];
        if (Directory.Exists(root))
        {
            foreach (var file in Directory.EnumerateFiles(root, "*", Everywhere))
            {
                files.TryAdd(Path.GetRelativePath(root, file).Replace('\\', '/'), file);
            }
        }
        return files;
    }

    private static int Rank(string folder, GameRelease release) =>
        folder.Equals(XEdit(release), StringComparison.OrdinalIgnoreCase) ? 0 : folder.Equals("xEdit", StringComparison.OrdinalIgnoreCase) ? 1 : 2;

    private static string XEdit(GameRelease release) => release switch
    {
        GameRelease.Fallout4 => "FO4Edit",
        GameRelease.Fallout4VR => "FO4VREdit",
        GameRelease.SkyrimSE or GameRelease.SkyrimSEGog => "SSEEdit",
        GameRelease.SkyrimVR => "TES5VREdit",
        GameRelease.SkyrimLE => "TES5Edit",
        _ => "xEdit",
    };
}
