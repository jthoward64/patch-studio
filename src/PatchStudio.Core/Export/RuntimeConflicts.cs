// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>Something an export changes that is not so in game.</summary>
/// <param name="Record">The record.</param>
/// <param name="RecordName">Its name, or editor ID when it has none.</param>
/// <param name="Change">What of it the export changes.</param>
/// <param name="UndoneBy">The rule that last changes it; null when nothing applies it.</param>
public sealed record RuntimeConflict(FormKey Record, string RecordName, ConflictAspect Change, RuntimeOrigin? UndoneBy);

public static class RuntimeConflicts
{
    private static readonly HashSet<string> PluginWriters = [EspWriter.Id, SpriggitWriter.Id];

    /// <summary>What an export changes that does not last in game, with the export installed after every other mod.</summary>
    /// <remarks>The game has the plugin's Edits before any runtime framework patches; the frameworks then patch in game order, reading
    /// the rule files installed, the export's among them.</remarks>
    /// <param name="plan">Which writer writes which Edits.</param>
    /// <param name="export">Writes the export into a folder as the user's export will.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="modlist">The modlist exported from.</param>
    /// <param name="modOf">The mod that installs a data file, null for none.</param>
    /// <param name="patchers">The installed patchers, opened again with the export installed.</param>
    /// <param name="recordsOf">Every record of a type, for runtime layers that read across records.</param>
    public static IReadOnlyList<RuntimeConflict> Find(
        ExportPlan plan, Func<string, ExportResult> export, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, Func<string, string?> modOf,
        IEnumerable<IPatcher> patchers, Func<string, IReadOnlyList<IRecordContext>> recordsOf)
    {
        var planned = plan.Assignments.SelectMany(a => a.Edits.Select(e => (Plugin: PluginWriters.Contains(a.Writer.Info.Id), e.Edit))).ToList();
        if (planned.Count == 0)
        {
            return [];
        }
        var folder = Directory.CreateTempSubdirectory("patchstudio-conflicts-").FullName;
        try
        {
            var installed = new ExportOverlay(modlist, folder, export(folder).Files);
            // the game has the export's plugin Edits on every record before any framework patches
            var plugin = plan.Assignments.Where(a => PluginWriters.Contains(a.Writer.Info.Id)).SelectMany(a => a.Edits).ToLookup(e => e.Edit.Target);
            var chain = new RuntimeChain([.. PatcherSessions.Open(patchers, installed).WithLayersRead().RuntimeLayers], installed, modOf, recordsOf, () => plugin);
            var conflicts = new List<RuntimeConflict>();
            foreach (var edits in planned.GroupBy(p => p.Edit.Target))
            {
                if (!records.TryGetValue(edits.Key, out var record))
                {
                    continue;
                }
                var runtime = chain.Effects(record, chain.Layers.Count, plugin);
                var game = EffectiveContext.Of(record, [.. plugin[edits.Key].Select(e => e.Edit), .. runtime.Select(e => e.Edit)], modlist);
                var intended = EffectiveContext.Of(record, edits.Select(e => e.Edit), modlist);
                foreach (var change in edits.Select(e => ConflictAspect.Of(e.Edit)).OfType<ConflictAspect>().Distinct())
                {
                    if (!Equals(change.In(intended), change.In(game)))
                    {
                        conflicts.Add(new RuntimeConflict(
                            record.FormKey, record.Name ?? record.EditorId ?? record.FormKey.ToString(), change,
                            runtime.LastOrDefault(e => change.Touches(e.Edit))?.Origin as RuntimeOrigin));
                    }
                }
            }
            return conflicts;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
