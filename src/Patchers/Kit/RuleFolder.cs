// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>One folder of a framework that keeps a folder of rule files per record type: the records it patches, how it is switched on and how a
/// line of it reads (RobCo Patcher, SkyPatcher).</summary>
/// <typeparam name="TLine">What reads one line.</typeparam>
public abstract class RuleFolder<TLine>
{
    /// <summary>The folder under the framework's root.</summary>
    public abstract string Name { get; }

    /// <summary>Its <c>[Patcher]</c> switch.</summary>
    public abstract string Switch { get; }

    /// <summary>Whether the folder is on when its switch is missing.</summary>
    public virtual bool OnByDefault => false;

    /// <summary>A <c>[Features]</c> switch the folder also needs to have any effect.</summary>
    public virtual string? Feature => null;

    /// <summary>The record types it patches.</summary>
    public abstract IReadOnlyList<string> RecordTypes { get; }

    /// <summary>The key naming its records by form.</summary>
    public abstract string Filter { get; }

    /// <summary>The key naming records of one of its types by form.</summary>
    public virtual string FilterOf(string recordType) => Filter;

    /// <summary>The rules a line makes; none when it changes nothing.</summary>
    public abstract IEnumerable<Rule> Read(TLine line);

    /// <summary>How the framework's writer writes one of its record types, in this folder under its switches.</summary>
    public RuleType Type(string recordType) =>
        RecordTypes.Contains(recordType) ? new(Name, FilterOf(recordType), Switch, Feature: Feature) : throw new ArgumentOutOfRangeException(nameof(recordType));

    /// <summary>One rule, or none when it changes nothing.</summary>
    protected static IEnumerable<Rule> One(RuleFilter filter, IEnumerable<Change> changes)
    {
        var list = changes.ToList();
        return list.Count == 0 ? [] : [new Rule(filter, list)];
    }
}
