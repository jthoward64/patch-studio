// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Light plugins that make form IDs a light plugin cannot hold, and full ones whose new records would fit a light plugin; reads every
/// plugin's records, so it runs when asked.</summary>
internal sealed class LightPluginsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("light", Strings.CheckLightName, Strings.CheckLightDescription, Kinds: new Dictionary<string, string>
    {
        ["OutOfRange"] = Strings.KindLightOutOfRange,
        ["CouldBeLight"] = Strings.KindLightCouldBe,
    });

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var modlist = ask.Modlist;
        var headers = modlist.Plugins.Where(p => p.Active && p.Header is not null).ToDictionary(p => p.Plugin, p => p.Header!);
        var game = modlist.GamePlugins ?? new HashSet<ModKey>();
        List<Finding> findings = [.. modlist.NewForms().Where(f => headers.ContainsKey(f.Plugin) && !game.Contains(f.Plugin)).Select(f => Of(f, headers[f.Plugin])).OfType<Finding>()];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckLightOk) : new HealthResult(Strings.CheckLightFound, findings);
    }

    private static Finding? Of(NewForms forms, PluginHeader header)
    {
        var (lowest, highest) = (PluginSlots.LightLowest, PluginSlots.LightHighest);
        var fits = forms.Count == 0 || (forms.Lowest >= lowest && forms.Highest <= highest);
        var name = forms.Plugin.FileName.String;
        return (header.Light, fits) switch
        {
            (true, false) => new Finding(HealthLevel.Problem, "OutOfRange",
                new PatcherText(Strings.FormatLightOutOfRange(name, $"{forms.Lowest:X6}", $"{forms.Highest:X6}", $"{lowest:X3}", $"{highest:X3}")), [new PluginSubject(forms.Plugin)]),
            (false, true) => new Finding(HealthLevel.Warning, "CouldBeLight", new PatcherText(Strings.FormatLightCouldBe(name, forms.Count)), [new PluginSubject(forms.Plugin)]),
            _ => null,
        };
    }
}
