// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>The spellings a deployed link may use for a folder a mod manager deploys from.</summary>
internal static class DeploymentRoots
{
    /// <returns>The folder itself and, when it is a link, its target.</returns>
    public static IEnumerable<string> Of(string directory)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        yield return full;
        if (LinkTarget(full) is { } target)
        {
            yield return target;
        }
    }

    public static string? LinkTarget(string directory) =>
        Directory.Exists(directory) && Directory.ResolveLinkTarget(directory, returnFinalTarget: true) is { } target
            ? Path.TrimEndingDirectorySeparator(target.FullName)
            : null;
}
