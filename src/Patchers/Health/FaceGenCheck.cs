// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>NPCs whose winning FaceGen mesh lacks a head part their winning record gives them, by the mod giving the mesh; reads every NPC's mesh, so it
/// runs when asked.</summary>
internal sealed class FaceGenCheck : IHealthCheck
{
    private const int Shown = 5;

    public HealthCheckInfo Info { get; } = new("facegen", Strings.CheckFaceGenName, Strings.CheckFaceGenDescription, Thorough: true, Kinds: new Dictionary<string, string>
    {
        ["Mismatched"] = Strings.KindFaceGenMismatched,
        ["Unreadable"] = Strings.KindFaceGenUnreadable,
        ["PluginsUnreadable"] = Strings.KindPluginsUnreadable,
    });

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var layer = ask.Project.Layers.FirstOrDefault(l => l.Made == GeneratorKind.NpcAppearance)?.Id;
        var reading = ask.Modlist.FaceGen();
        List<Finding> findings =
        [
            .. reading.Mismatches.GroupBy(m => (m.FaceGenMod, m.Unreadable)).Select(g => new Finding(
                HealthLevel.Warning, g.Key.Unreadable ? "Unreadable" : "Mismatched",
                new PatcherText(g.Key.Unreadable
                    ? Strings.FormatFaceGenUnreadable(g.Count(), g.Key.FaceGenMod)
                    : Strings.FormatFaceGenMismatched(g.Count(), g.Key.FaceGenMod, Punctuation.Shortened([.. g.SelectMany(Parts).Distinct(StringComparer.Ordinal)], Shown))),
                [new ModSubject(g.Key.FaceGenMod), .. g.Select(m => new RecordSubject(m.Npc, "Npc"))],
                layer is null ? null : new OpenNpcAppearance(layer, [.. g.Select(m => m.Npc)]))),
        ];
        var text = findings.Count == 0 ? Strings.CheckFaceGenOk : Strings.CheckFaceGenFound;
        if (reading.UnreadablePlugins.Count > 0)
        {
            findings.Add(new(
                HealthLevel.Info, "PluginsUnreadable",
                new PatcherText(Strings.FormatFaceGenPluginsUnreadable(Punctuation.Shortened([.. reading.UnreadablePlugins.Select(p => p.FileName.String)], Shown))),
                [.. reading.UnreadablePlugins.Select(p => new PluginSubject(p))]));
        }
        return new HealthResult(text, findings);
    }

    private static IEnumerable<string> Parts(FaceGenMismatch mismatch) =>
    [
        .. mismatch.Missing.Select(p => p.InMesh.Count > 0 ? Strings.FormatFaceGenInPlaceOf(p.EditorId, string.Join('/', p.InMesh)) : p.EditorId),
        .. mismatch.Unresolved.Select(k => Strings.FormatFaceGenNoPlugin(k.ToString())),
        .. mismatch.NullLinks > 0 ? [Strings.FaceGenEmptyLink] : Array.Empty<string>(),
    ];
}
