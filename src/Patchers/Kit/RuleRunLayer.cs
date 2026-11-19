// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>A runtime layer that applies a framework's rules to one record at a time through a <see cref="RuleRun"/>.</summary>
public abstract class RuleRunLayer : IRuntimeLayer
{
    /// <inheritdoc/>
    public abstract RuntimeLayerInfo Info { get; }

    /// <inheritdoc/>
    public abstract IReadOnlyList<string> Problems { get; }

    /// <inheritdoc/>
    public abstract IReadOnlySet<string> ProblemFiles { get; }

    /// <inheritdoc/>
    public abstract IReadOnlyList<Rule> Rules { get; }

    /// <inheritdoc/>
    public virtual IEnumerable<NpcGroup> NpcGroups => NpcGroup.Filtered(Rules);

    /// <inheritdoc/>
    public virtual void Connect(IRuntimeRecords records)
    {
    }

    /// <inheritdoc/>
    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => Run(record)?.Edits() ?? [];

    /// <inheritdoc/>
    public IEnumerable<RuleMatch> Matches(IRecordContext record) => Run(record)?.Matches ?? [];

    /// <summary>The framework's rules applied to the record as it applies them; null for a record it leaves alone.</summary>
    protected abstract RuleRun? Run(IRecordContext record);
}
