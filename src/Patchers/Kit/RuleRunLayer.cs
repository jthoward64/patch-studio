// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>A runtime layer that applies a framework's rules to one record at a time through a <see cref="RuleRun"/>.</summary>
public abstract class RuleRunLayer : IRuntimeLayer
{
    /// <inheritdoc/>
    public abstract RuntimeLayerInfo Info { get; }

    /// <inheritdoc/>
    public abstract IReadOnlyList<UnreadLines> Problems { get; }

    /// <inheritdoc/>
    public abstract IReadOnlyList<Rule> Rules { get; }

    /// <inheritdoc/>
    public virtual IEnumerable<NpcGroup> NpcGroups => NpcGroup.Filtered(Rules);

    /// <inheritdoc/>
    public virtual void Connect(IRuntimeRecords records)
    {
    }

    /// <inheritdoc/>
    public virtual double StatScale(NpcStat stat) => 1;

    /// <inheritdoc/>
    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => Run(record)?.Edits() ?? [];

    /// <inheritdoc/>
    public RuntimeOutcome Outcome(IRecordContext record) => Run(record)?.Outcome() ?? RuntimeOutcome.None;

    /// <inheritdoc/>
    public IEnumerable<RuleMatch> Matches(IRecordContext record) => Run(record)?.Matches ?? [];

    /// <inheritdoc/>
    /// <remarks>Alike when neither layer expands records of the type, or both are alike beyond their rules and offer the record the same rules in
    /// the same order.</remarks>
    public virtual bool ExpandsAsBefore(IRuntimeLayer before, IRecordContext record, RuntimeOutcome expanded) =>
        before is RuleRunLayer earlier && earlier.GetType() == GetType()
        && ((Leaves(record.RecordType) && earlier.Leaves(record.RecordType))
            || (Alike(earlier) && RulesFor(record, expanded) is { } mine && earlier.RulesFor(record, expanded) is { } theirs && mine.SequenceEqual(theirs)));

    /// <summary>The framework's rules applied to the record as it applies them; null for a record it leaves alone.</summary>
    protected abstract RuleRun? Run(IRecordContext record);

    /// <summary>Whether the layer expands no record of the type, whatever its rules say.</summary>
    /// <param name="recordType">As <see cref="IRecordContext.RecordType"/> names it.</param>
    protected virtual bool Leaves(string recordType) => false;

    /// <summary>Whether the layer applies its rules as <paramref name="before"/> does, all but which rules they are.</summary>
    /// <param name="before">A layer of the same type.</param>
    protected virtual bool Alike(RuleRunLayer before) => true;

    /// <summary>Every rule that can take part in expanding the record, in the order applied, given what the layer expanded it to; null when it
    /// cannot tell.</summary>
    /// <param name="record">As for <see cref="Expand"/>.</param>
    /// <param name="expanded">What a layer of this type expanded the record to.</param>
    protected virtual IReadOnlyList<Rule>? RulesFor(IRecordContext record, RuntimeOutcome expanded) => null;
}
