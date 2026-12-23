// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Spoken lines no voice type has a sound file for, by the plugin whose folder the game looks in; works out who can say every line, so it
/// runs when asked.</summary>
internal sealed class VoiceLinesCheck : IHealthCheck
{
    private const int Shown = 5;
    private const string Responses = "DialogResponses";

    public HealthCheckInfo Info { get; } = new("voices", Strings.CheckVoiceLinesName, Strings.CheckVoiceLinesDescription, Thorough: true, Kinds: new Dictionary<string, string>
    {
        ["NoFile"] = Strings.KindVoiceLinesNoFile,
        ["OtherName"] = Strings.KindVoiceLinesOtherName,
        ["PartlyVoiced"] = Strings.KindVoiceLinesPartlyVoiced,
        ["WithoutLip"] = Strings.KindVoiceLinesWithoutLip,
        ["Looping"] = Strings.KindVoiceLinesLooping,
        ["Unsolved"] = Strings.KindVoiceLinesUnsolved,
        ["PluginsUnreadable"] = Strings.KindPluginsUnreadable,
    });

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var reading = ask.Modlist.VoiceLines();
        var synth = ask.Modlist.Release.ToCategory() == GameCategory.Fallout4 && ask.Project.Layers.All(l => l.Tool != ToolKind.XVaSynth) ? new AddToolLayer(ToolKind.XVaSynth) : null;
        List<Finding> findings =
        [
            .. reading.Unvoiced.Where(l => l.OtherName is null).GroupBy(l => l.Plugin).Select(g => new Finding(
                HealthLevel.Warning, "NoFile",
                new PatcherText(Strings.FormatVoiceLinesNoFile(g.Count(), g.Key.FileName, Punctuation.Shortened(VoiceTypes(g), Shown))),
                [new PluginSubject(g.Key), .. Records(g.Select(l => l.Response))], synth)),
            .. reading.Unvoiced.Where(l => l.OtherName is not null).GroupBy(l => l.Plugin).Select(g => new Finding(
                HealthLevel.Warning, "OtherName",
                new PatcherText(Strings.FormatVoiceLinesOtherName(g.Count(), g.Key.FileName, g.First().OtherName, g.First().FileName)),
                [new PluginSubject(g.Key), .. Records(g.Select(l => l.Response))])),
        ];
        var text = findings.Count == 0 ? Strings.CheckVoiceLinesOk : Strings.CheckVoiceLinesFound;
        findings.AddRange(reading.PartlyVoiced.OrderBy(p => p.Key.FileName.String, StringComparer.OrdinalIgnoreCase).Select(p => new Finding(
            HealthLevel.Info, "PartlyVoiced", new PatcherText(Strings.FormatVoiceLinesPartlyVoiced(p.Value, p.Key.FileName)), [new PluginSubject(p.Key)])));
        findings.AddRange(reading.WithoutLip.OrderBy(p => p.Key.FileName.String, StringComparer.OrdinalIgnoreCase).Select(p => new Finding(
            HealthLevel.Info, "WithoutLip", new PatcherText(Strings.FormatVoiceLinesWithoutLip(p.Value, p.Key.FileName)), [new PluginSubject(p.Key)],
            ask.Project.Layers.Any(l => l.Tool == ToolKind.LipGenerator) ? null : new AddToolLayer(ToolKind.LipGenerator))));
        if (reading.Looping.Count > 0)
        {
            findings.Add(new(
                HealthLevel.Info, "Looping", new PatcherText(Strings.FormatVoiceLinesLooping(Punctuation.Shortened(reading.Looping, Shown))),
                [.. reading.Looping.Select(r => r.ModKey).Distinct().Select(p => new PluginSubject(p))]));
        }
        if (reading.Unsolved.Count > 0)
        {
            findings.Add(new(HealthLevel.Info, "Unsolved", new PatcherText(Strings.FormatVoiceLinesUnsolved(reading.Unsolved.Count)), [.. Records(reading.Unsolved)]));
        }
        if (reading.UnreadablePlugins.Count > 0)
        {
            findings.Add(new(
                HealthLevel.Info, "PluginsUnreadable",
                new PatcherText(Strings.FormatVoiceLinesPluginsUnreadable(Punctuation.Shortened([.. reading.UnreadablePlugins.Select(p => p.FileName.String)], Shown))),
                [.. reading.UnreadablePlugins.Select(p => new PluginSubject(p))]));
        }
        return new HealthResult(text, findings);
    }

    // the voice types most of the lines are for first
    private static List<string> VoiceTypes(IEnumerable<UnvoicedLine> lines) =>
    [
        .. lines.SelectMany(l => l.VoiceTypes).GroupBy(v => v, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(v => v.Count()).ThenBy(v => v.Key, StringComparer.OrdinalIgnoreCase).Select(v => v.Key),
    ];

    private static IEnumerable<Subject> Records(IEnumerable<Mutagen.Bethesda.Plugins.FormKey> responses) =>
        responses.Distinct().Select(r => new RecordSubject(r, Responses));
}
