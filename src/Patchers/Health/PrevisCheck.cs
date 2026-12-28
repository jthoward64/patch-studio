// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins breaking or turning off Fallout 4 cells' precombined meshes or previs; for those a rebuild fixes, a Precombines and Previs layer, or
/// the cells setting of the one the project has.</summary>
internal sealed class PrevisCheck : IHealthCheck
{
    internal const string Broken = "BrokenCells";

    private const int ShownKinds = 4;

    public HealthCheckInfo Info { get; } = new("previs", Strings.CheckPrevisName, Strings.CheckPrevisDescription);

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        FindingAction fix = ask.Project.Layers.FirstOrDefault(l => l.Enabled && l.Tool == ToolKind.Previsibine) is { } layer
            ? new OpenLayerSettings(layer.Id, Broken)
            : new AddToolLayer(ToolKind.Previsibine);
        List<Finding> findings =
        [
            .. ask.Modlist.PrevisFaults()
                .GroupBy(f => (f.Blamed, Level: Level(f.Kind), Rebuilds: f.Kind.Rebuilds(), Light: f.Kind == PrevisFaultKind.LightPlugin))
                .OrderByDescending(g => g.Key.Level)
                .Select(g => Finding(g.Key.Blamed.FileName.String, g.Key.Level, g.Key.Rebuilds, g.Key.Light, [.. g], fix)),
        ];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckPrevisOk) : new HealthResult(Strings.CheckPrevisFound, findings);
    }

    private static Finding Finding(string plugin, HealthLevel level, bool rebuilds, bool light, IReadOnlyList<PrevisFault> faults, FindingAction fix)
    {
        var cells = faults.Select(f => f.Cell).Distinct().ToList();
        var kinds = Punctuation.Shortened([.. faults.Select(f => Label(f.Kind)).Distinct()], ShownKinds);
        var (code, text) = rebuilds ? ("PrevisBroken", Strings.FormatPrevisBroken(plugin, cells.Count, kinds))
            : light ? ("PrevisLightPlugin", Strings.FormatPrevisLightPlugin(plugin, cells.Count))
            : ("PrevisTurnedOff", Strings.FormatPrevisTurnedOff(plugin, cells.Count, kinds));
        return new(level, code, new PatcherText(text),
            [new PluginSubject(faults[0].Blamed), .. cells.Select(c => new RecordSubject(c, "Cell"))], rebuilds ? fix : null);
    }

    private static HealthLevel Level(PrevisFaultKind kind) => kind is PrevisFaultKind.LightPlugin or PrevisFaultKind.PrevisTurnedOff or PrevisFaultKind.PrecombinesRemoved
        or PrevisFaultKind.PrecombinesUndated or PrevisFaultKind.ModelChanged ? HealthLevel.Warning : HealthLevel.Problem;

    private static string Label(PrevisFaultKind kind) => kind switch
    {
        PrevisFaultKind.PrevisTurnedOff => Strings.PrevisKindOff,
        PrevisFaultKind.PrecombinesRemoved or PrevisFaultKind.PrecombinesUndated => Strings.PrevisKindPrecombinesOff,
        PrevisFaultKind.ReferencesFromBelow => Strings.PrevisKindFromBelow,
        PrevisFaultKind.TurnedOffByGame => Strings.PrevisKindGameOff,
        PrevisFaultKind.Outdated or PrevisFaultKind.ModelChanged => Strings.PrevisKindOutdated,
        PrevisFaultKind.StillDrawn or PrevisFaultKind.Moved or PrevisFaultKind.NotCombinable => Strings.PrevisKindReferences,
        PrevisFaultKind.DeletedInPrevis => Strings.PrevisKindDeleted,
        PrevisFaultKind.MeshMissing => Strings.PrevisKindMissing,
        PrevisFaultKind.PrevisMissing => Strings.PrevisKindFileMissing,
        PrevisFaultKind.PrevisOlder or PrevisFaultKind.PrevisForOther or PrevisFaultKind.LandAfterPrevis => Strings.PrevisKindPrevisOutdated,
        PrevisFaultKind.PrevisFromBelow => Strings.PrevisKindPrevisFromBelow,
        _ => Strings.PrevisKindElsewhere,
    };
}
