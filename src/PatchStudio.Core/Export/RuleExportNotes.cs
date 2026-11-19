// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <summary>Why a rule's Edits are written record by record rather than as one rule.</summary>
public enum RuleSplitReason
{
    NotOneRecordType,
    DiffersByRecord,
    WriterCannotWrite,
    FindsDifferently,
}

/// <summary>A rule over <paramref name="Records"/> records whose Edits go to more than one writer, so it is written record by record.</summary>
public sealed record RuleAcrossWriters(int Records, IReadOnlyList<WriterInfo> Writers) : Problem
{
    public bool Equals(RuleAcrossWriters? other) => other is not null && Records == other.Records && Writers.SequenceEqual(other.Writers);

    public override int GetHashCode() => HashCode.Combine(Records, Writers.Count);
}

/// <summary>A rule written to a plugin as the records it matches now, so a record a mod adds later does not get it.</summary>
public sealed record RuleAsMatchedNow(int Records, WriterInfo Writer) : Problem;

/// <summary>A rule written to <paramref name="Writer"/> record by record.</summary>
/// <param name="Records">How many records the rule matches.</param>
/// <param name="Writer">The writer its Edits go to.</param>
/// <param name="Reason">Why it is not written as one rule.</param>
/// <param name="FoundInGame">For <see cref="RuleSplitReason.FindsDifferently"/>, how many records the written rule would find in game.</param>
public sealed record RuleRecordByRecord(int Records, WriterInfo Writer, RuleSplitReason Reason, int? FoundInGame = null) : Problem;
