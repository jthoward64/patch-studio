// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>One folder of RobCo Patcher's: the records it patches and how a line of it reads (object_*.cpp); its switch is off when missing.</summary>
internal abstract class RobCoFolder : RuleFolder<RobCoLineReader>
{
    /// <summary>Whether a file named for a plugin is read only while that plugin is loaded.</summary>
    public virtual bool GatedByPlugin => true;

    /// <summary>Whether RobCo throws reading the line, which ends its whole run before it applies any line of the file.</summary>
    public virtual bool AbortsReading(RobCoText text) => false;

    /// <summary>Whether RobCo throws applying the line, which ends its whole run after the lines before it.</summary>
    public virtual bool AbortsApplying(RobCoText text) => false;

    /// <summary>Whether a <c>form=number[~number]</c> list has a number <c>std::stof</c> cannot read.</summary>
    protected static bool BadNumbers(RobCoText text, string key, string pattern) =>
        text.Raw(key) is { } raw
        && Patterns.Of(pattern, RegexOptions.CultureInvariant).Matches(raw)
            .SelectMany(m => m.Groups.Cast<Group>().Skip(2).Where(g => g.Success))
            .Any(g => CNumbers.Stof(g.Value).Error != CNumberError.None);

    // utility.cpp:909
    protected const string FormNumbers = @"([^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8})\s*=\s*([\d.]+)(?:\s*~\s*([\d.]+))?";
}
