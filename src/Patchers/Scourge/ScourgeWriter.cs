// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Scourge;

/// <summary>
/// Writes NPCs' stat ranges as SCOURGE reads them: a YAML file naming each NPC in a filter for its Global set, a plugin of those Globals, and an
/// MCM menu of them. Each set gives every stat the NPC ends up with, the installed ranges with the project's laid over them, since the last
/// filter an NPC matches sets every stat's multiplier.
/// </summary>
internal sealed class ScourgeWriter(IModlistContext modlist, Lazy<ScourgeRuntimeLayer> installed) : IWriter
{
    public WriterInfo Info { get; } = ScourgeFramework.Identity.Writer(Strings.WriterDescription) with { OneFile = true };

    // values SCOURGE holds as floats, on an NPC no exclusion keyword keeps from rolling the stat
    public bool CanExpress(Edit edit, IRecordContext target) =>
        edit.Change is SetStatRange { Stat: var stat, Range: var range } && target.RecordType == "Npc"
        && new[] { range.Min, range.Max, range.Bias, range.Mult }.All(v => double.IsFinite(v) && Floats.Shortest((float)v) == v)
        && !(range.Enabled && (target.Keywords.Contains(ScourgeFramework.ExcludeAll) || target.Keywords.Contains(ScourgeStats.Exclusion(stat))));

    public WriteResult Write(WriteRequest request)
    {
        var ranges = request.Edits.GroupBy(e => e.Target).ToDictionary(
            g => request.Records[g.Key],
            IReadOnlyDictionary<NpcStat, StatRange> (g) =>
            {
                var npc = Installed(request.Records[g.Key]);
                foreach (var set in g.Select(e => (SetStatRange)e.Change))
                {
                    npc[set.Stat] = set.Range;
                }
                return npc;
            });
        var plugin = ModKey.FromFileName($"{request.Name} - SCOURGE.esp");
        var sets = ScourgeSets.Of(request.Name, ranges, modlist);
        var (mod, globals) = ScourgeGlobalsPlugin.Of(plugin, sets);
        using (var written = new MemoryStream())
        {
            mod.WriteToBinary(written, new BinaryWriteParameters { MastersListContent = MastersListContentOption.NoCheck });
            request.Output.Write(plugin.FileName, written.ToArray());
        }
        var yaml = $"{ScourgeFramework.Folder}/zz_{request.Name}.yaml";
        request.Output.WriteLines(yaml, ScourgeYaml.Lines(sets));
        var mcm = $"MCM/Config/{ScourgeMcm.Folder(plugin)}/config.json";
        request.Output.WriteText(mcm, ScourgeMcm.Of(plugin, sets, globals));
        return new WriteResult([plugin.FileName, yaml, mcm], [.. Later(yaml).Select(f => new PatcherText(Strings.FormatWriterOrder(f)))]);
    }

    private Dictionary<NpcStat, StatRange> Installed(IRecordContext npc) =>
        installed.Value.Expand(npc).Select(e => (SetStatRange)e.Edit.Change).ToDictionary(s => s.Stat, s => s.Range);

    // installed files SCOURGE reads after the written one, whose filters would win
    private IEnumerable<string> Later(string yaml) =>
        ScourgeFilters.Files(modlist).Where(f => FolderWalk.Order.Compare(Path.GetFileName(f), Path.GetFileName(yaml)) > 0);
}
