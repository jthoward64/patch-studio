// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>Armors the naked body shows through, as where they were made for another body, by the mod giving their meshes and whom they are worn by.</summary>
internal sealed class PoorFitCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("poorfit", Strings.CheckPoorFitName, Strings.CheckPoorFitDescription, Thorough: true, Kinds: new Dictionary<string, string>
    {
        ["PoorFitWomen"] = Strings.KindPoorFitWomen,
        ["PoorFitMen"] = Strings.KindPoorFitMen,
    });

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Project.PoorFit() is not { } armors)
        {
            return HealthResult.Ok(Strings.CheckPoorFitNotMeasured);
        }
        var built = ask.Modlist.BodySlideBuilds();
        List<Finding> findings =
        [
            .. armors.GroupBy(a => (a.Mod, a.Sex)).Select(g =>
            {
                List<BodySlideSet> sets = [.. g.SelectMany(a => Rebuilt(a, built)).Distinct()];
                var text = g.Key.Sex == MaleFemaleGender.Female ? Strings.FormatPoorFitWomen(g.Count(), g.Key.Mod) : Strings.FormatPoorFitMen(g.Count(), g.Key.Mod);
                return new Finding(
                    HealthLevel.Info, g.Key.Sex == MaleFemaleGender.Female ? "PoorFitWomen" : "PoorFitMen",
                    new PatcherText(sets.Count > 0 ? $"{text} {Strings.FormatPoorFitBodySlide(sets.Count)}" : text),
                    [new ModSubject(g.Key.Mod), .. g.Select(a => new RecordSubject(a.Armor, "Armor"))],
                    sets.Count > 0 ? new ChooseOutfits(sets) : null);
            }),
        ];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckPoorFitOk) : new HealthResult(Strings.CheckPoorFitFound, findings);
    }

    // the outfits building a mesh this wearer alone wears that no output mod holds
    private static IEnumerable<BodySlideSet> Rebuilt(PoorFitArmor armor, BodySlideBuilds? built) =>
        built is null ? [] : armor.Meshes.Except(armor.Shared, StringComparer.OrdinalIgnoreCase).Where(m => !built.BuiltMeshes.Contains(m))
            .SelectMany(m => built.Builders.GetValueOrDefault(m) ?? []);
}
