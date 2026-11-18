// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>One folder of SkyPatcher's: the records it patches and how a line of it reads.</summary>
internal abstract class SkyPatcherFolder
{
    /// <summary>The folder under the root.</summary>
    public abstract string Name { get; }

    /// <summary>Its <c>[Patcher]</c> switch.</summary>
    public abstract string Switch { get; }

    /// <summary>Whether the folder is on when its switch is missing.</summary>
    public virtual bool OnByDefault => false;

    /// <summary>A <c>[Features]</c> switch the folder also needs to have any effect.</summary>
    public virtual string? Feature => null;

    /// <summary>The record types it patches.</summary>
    public abstract IReadOnlyList<string> RecordTypes { get; }

    /// <summary>The rules a line makes; none when it changes nothing.</summary>
    public abstract IEnumerable<Rule> Read(SkyPatcherLineReader line);

    protected static IEnumerable<Rule> One(RuleFilter filter, IEnumerable<Change> changes)
    {
        var list = changes.ToList();
        return list.Count == 0 ? [] : [new Rule(filter, list)];
    }
}
