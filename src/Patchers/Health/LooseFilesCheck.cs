// SPDX-FileCopyrightText: 2024-2026 wxMichael
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-2.0-or-later
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Services/Scanner.cs

using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Previs and AnimTextData files mods leave loose rather than in an archive.</summary>
internal sealed class LooseFilesCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("loose", Strings.CheckLooseName, Strings.CheckLooseDescription, Kinds: new Dictionary<string, string>
    {
        ["LoosePrevis"] = Strings.KindLoosePrevis,
        ["LooseAnimTextData"] = Strings.KindLooseAnimTextData,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<Finding> findings =
        [
            .. Loose(ask.Modlist, "LoosePrevis", Strings.FormatLoosePrevis, "Vis", "Meshes/Precombined"),
            .. Loose(ask.Modlist, "LooseAnimTextData", Strings.FormatLooseAnimTextData, "Meshes/AnimTextData"),
        ];
        return new HealthResult(findings.Count == 0 ? Strings.CheckLooseOk : Strings.CheckLooseFound, findings);
    }

    private static IEnumerable<Finding> Loose(IModlistContext modlist, string code, Func<object?, object?, string> text, params string[] folders) =>
        folders.SelectMany(f => modlist.FilesUnder(f).Where(modlist.IsLoose).Select(p => (Folder: f, Mod: modlist.ModOf(p))))
            .GroupBy(f => f.Mod)
            .Select(g => new Finding(HealthLevel.Warning, code, new PatcherText(text(g.Count(), g.Key ?? Strings.OutsideAnyMod)),
                g.Key is { } mod ? [new ModSubject(mod)] : [.. g.Select(f => f.Folder).Distinct().Select(f => new FileSubject(f))]));
}
