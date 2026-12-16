// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Dsd;

/// <summary>The strings DSD gives a record: the lines it keeps for the record's form, each applied as the game applies its type.</summary>
/// <remarks>
/// Every line applies at <c>kDataLoaded</c> here, as most do in game (main.cpp); an NPC's name applies as NPCs load and descriptions, topics,
/// prompts and responses as the game shows them, so those apply before and after the others of the record. A line naming a form of another
/// record type than its type names is left out, though DSD applies a name or description to any form keeping one.
/// </remarks>
internal sealed class DsdRuntimeLayer(IModlistContext modlist, DsdRules rules) : RuleRunLayer
{
    public override RuntimeLayerInfo Info { get; } = DsdFramework.Identity.Layer(
        new HashSet<Type> { typeof(SetName), typeof(SetDescription), typeof(SetText) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, DsdFramework.Dll),
        Strings.LayerDescription, types: rules.Types);

    public override IReadOnlyList<string> Problems => rules.Problems;

    public override IReadOnlySet<string> ProblemFiles => rules.ProblemFiles;

    public override IReadOnlyList<Rule> Rules => field ??= [.. rules.Entries.Select(e => e.Rule)];

    protected override bool Leaves(string recordType) => !rules.Types.Contains(recordType);

    protected override RuleRun? Run(IRecordContext record)
    {
        if (!rules.Standing.TryGetValue(record.FormKey, out var standing) || !standing.Any(s => s.Entry.Type.RecordType == record.RecordType))
        {
            return null;
        }
        var run = new RuleRun(record, modlist);
        foreach (var (entry, dropped, decided) in standing.Where(s => s.Entry.Type.RecordType == record.RecordType))
        {
            foreach (var lost in dropped)
            {
                run.Overridden(lost.Rule.Changes, lost.Source, entry.Source);
            }
            if (decided)
            {
                run.Apply(entry.Rule.Changes, entry.Source);
            }
            else
            {
                run.Undecided(entry.Rule.Changes, entry.Source);
            }
        }
        return run;
    }
}
