// SPDX-FileCopyrightText: 2024-2026 wxMichael
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-2.0-or-later
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Services/Scanner.cs

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>F4SE's scripts replaced by ones for another game version or not F4SE's, and a script known to break saving.</summary>
internal sealed class ScriptsCheck : IHealthCheck
{
    private const int Shown = 5;
    private const uint BadCapsWidget = 0x55FD25DB;

    public HealthCheckInfo Info { get; } = new("scripts", Strings.CheckScriptsName, Strings.CheckScriptsDescription, Kinds: new Dictionary<string, string>
    {
        ["BreaksSaving"] = Strings.KindScriptBreaksSaving,
        ["OtherVersion"] = Strings.KindScriptsOtherVersion,
        ["NotExtenders"] = Strings.KindScriptsNotExtenders,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var modlist = ask.Modlist;
        List<Finding> findings =
        [
            .. ask.Modlist.GameVersion is { } game && ExtenderScripts.Knows(game) ? Replaced(modlist, game) : [],
            .. modlist.FilesUnder("Scripts").Where(p => Path.GetFileName(p).Equals("CapsWidget.pex", StringComparison.OrdinalIgnoreCase) && modlist.Checksum(p) == BadCapsWidget)
                .Select(p => new Finding(HealthLevel.Problem, "BreaksSaving", new PatcherText(Strings.FormatScriptBreaksSaving(p, Giver(modlist.ModOf(p)))), [new FileSubject(p)])),
        ];
        return new HealthResult(findings.Count == 0 ? Strings.CheckScriptsOk : Strings.CheckScriptsFound, findings);
    }

    private static IEnumerable<Finding> Replaced(IModlistContext modlist, Version game)
    {
        var release = new Version(game.Major, game.Minor, game.Build);
        // the game's own archives hold the scripts F4SE replaces
        var scripts = ExtenderScripts.Names
            .Select(n => (Name: n, Path: $"Scripts/{n}"))
            .Where(s => modlist.FileExists(s.Path) && (modlist.IsLoose(s.Path) || modlist.ModOf(s.Path) is not null))
            .Select(s => (s.Name, s.Path, Mod: modlist.ModOf(s.Path), For: ExtenderScripts.MadeFor(s.Name, modlist.Checksum(s.Path) ?? 0)))
            .ToList();
        // with none as F4SE installs them, F4SE is a build these checksums do not cover
        var covered = scripts.Any(s => s.For == release);
        return scripts.Where(s => s.For is null ? covered : s.For != release)
            .GroupBy(s => (s.Mod, Unknown: s.For is null))
            .Select(g => new Finding(
                g.Key.Unknown ? HealthLevel.Warning : HealthLevel.Problem, g.Key.Unknown ? "NotExtenders" : "OtherVersion",
                new PatcherText((g.Key.Unknown ? (Func<object?, object?, object?, object?, string>)Strings.FormatScriptsNotExtenders : Strings.FormatScriptsOtherVersion)(
                    g.Count(), Giver(g.Key.Mod), game.ToString(3), Punctuation.Shortened([.. g.Select(s => s.Name)], Shown))),
                [.. g.Key.Mod is { } mod ? [new ModSubject(mod)] : Array.Empty<Subject>(), .. g.Select(s => new FileSubject(s.Path))]));
    }

    private static string Giver(string? mod) => mod ?? Strings.OutsideAnyMod;
}
