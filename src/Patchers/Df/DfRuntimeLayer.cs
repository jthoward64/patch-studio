// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Df;

/// <summary>The description Description Framework shows for a record: its own line's, else that of a keyword it carries (Configuration.cpp:166-190).</summary>
/// <remarks>Keywords are tried in the record's keyword order, which the record's keyword set does not keep, so keywords whose descriptions differ leave it undecided.</remarks>
internal sealed class DfRuntimeLayer(IModlistContext modlist, DfRules rules) : RuleRunLayer
{
    public override RuntimeLayerInfo Info { get; } = DfFramework.Identity.Layer(
        new HashSet<Type> { typeof(SetDescription) }, new RuntimeStage(ExtenderMessage.SkseItemShown, DfFramework.Dll), Strings.LayerDescription);

    public override IReadOnlyList<string> Problems => [];

    public override IReadOnlySet<string> ProblemFiles => new HashSet<string>();

    public override IReadOnlyList<Rule> Rules => [.. rules.Lines.Select(DfRules.AsRule)];

    // alike when the entries the record can take, its own and its keywords', are the same
    public override bool ExpandsAsBefore(IRuntimeLayer before, IRecordContext record, IReadOnlyList<RuntimeEdit> expanded) =>
        before is DfRuntimeLayer earlier && Same(earlier, record.FormKey)
        && (record as EffectiveContext ?? new RuleRun(record, modlist).Current).Keywords.All(k => Same(earlier, k));

    private bool Same(DfRuntimeLayer earlier, Mutagen.Bethesda.Plugins.FormKey form) =>
        Equals(rules.Standing.GetValueOrDefault(form), earlier.Read.Standing.GetValueOrDefault(form));

    private DfRules Read => rules;

    protected override RuleRun? Run(IRecordContext record)
    {
        var run = new RuleRun(record, modlist);
        IReadOnlyList<DfEntry> found = rules.Standing.TryGetValue(record.FormKey, out var own)
            ? [own]
            : [.. run.Current.Keywords.Select(rules.Standing.GetValueOrDefault).OfType<DfEntry>()];
        if (found.Count == 0)
        {
            return null;
        }
        if (found.DistinctBy(e => e.Text).Count() == 1)
        {
            run.Apply([new SetDescription(found[0].Text)], found[0].Source);
        }
        else
        {
            foreach (var entry in found)
            {
                run.Undecided([new SetDescription(entry.Text)], entry.Source);
            }
        }
        return run;
    }
}
