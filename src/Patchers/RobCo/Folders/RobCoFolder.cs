// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>One folder of RobCo Patcher's: the records it patches and how a line of it reads (object_*.cpp).</summary>
internal abstract class RobCoFolder
{
    /// <summary>The folder under the root.</summary>
    public abstract string Name { get; }

    /// <summary>Its <c>[Patcher]</c> switch, off when missing.</summary>
    public abstract string Switch { get; }

    /// <summary>The record types it patches.</summary>
    public abstract IReadOnlyList<string> RecordTypes { get; }

    /// <summary>Whether a file named for a plugin is read only while that plugin is loaded.</summary>
    public virtual bool GatedByPlugin => true;

    /// <summary>The rules a line makes; none when it changes nothing.</summary>
    public abstract IEnumerable<Rule> Read(RobCoLineReader line);

    /// <summary>Whether RobCo throws reading the line, which ends its whole run.</summary>
    public virtual bool Aborts(RobCoText text) => false;

    protected static IEnumerable<Rule> One(RuleFilter filter, IEnumerable<Change> changes)
    {
        var list = changes.ToList();
        return list.Count == 0 ? [] : [new Rule(filter, list)];
    }

    /// <summary>Whether a <c>form=number[~number]</c> list has a number <c>std::stof</c> cannot read.</summary>
    protected static bool BadNumbers(RobCoText text, string key, string pattern) =>
        text.Raw(key) is { } raw
        && Patterns.Of(pattern, RegexOptions.CultureInvariant).Matches(raw)
            .SelectMany(m => m.Groups.Cast<Group>().Skip(2).Where(g => g.Success))
            .Any(g => CNumbers.Stof(g.Value).Error != CNumberError.None);

    // utility.cpp:909
    protected const string FormNumbers = @"([^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8})\s*=\s*([\d.]+)(?:\s*~\s*([\d.]+))?";
}
