// SPDX-FileCopyrightText: 2024-2026 wxMichael
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-2.0-or-later
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Models/Game.Problems.cs

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Fallout 4 before 1.10.980 reads version 1 BA2s only; an F4SE plugin has it read the later versions, and newer games must not have that plugin.</summary>
internal static class ArchiveVersions
{
    private const string Backport = "BackportedBA2Support.dll";
    private const int Shown = 5;

    /// <param name="loaded">The archives the game loads.</param>
    /// <param name="game">The game's version; null finds nothing.</param>
    /// <param name="plugins">The file names in the F4SE plugin folder.</param>
    public static IEnumerable<Finding> Of(IReadOnlyList<LoadedArchive> loaded, Version? game, IReadOnlySet<string> plugins)
    {
        if (game is null)
        {
            yield break;
        }
        var installed = plugins.Contains(Backport);
        if (game >= Fallout4Versions.NextGen)
        {
            if (installed)
            {
                yield return new(HealthLevel.Problem, "BackportUnneeded", new PatcherText(Strings.FormatArchivesBackportUnneeded(Backport, game.ToString(3))),
                    [new FileSubject($"F4SE/Plugins/{Backport}")]);
            }
        }
        else if (!installed && loaded.Where(a => a.Version > 1).Select(a => a.Name).ToList() is { Count: > 0 } newer)
        {
            yield return new(HealthLevel.Problem, "BackportMissing",
                new PatcherText(Strings.FormatArchivesBackportMissing(newer.Count, game.ToString(3), Backport, Punctuation.Shortened(newer, Shown))),
                [.. newer.Select(a => new FileSubject(a))]);
        }
    }
}
