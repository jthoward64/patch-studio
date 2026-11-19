// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.RobCo;

/// <summary>Keys that set a field holding one form, read as <see cref="SetLink"/>.</summary>
internal static class RobCoLinks
{
    /// <summary><c>null</c> empties the field where the folder reads it so, and a form of the type sets it; any other form, or none, does nothing.</summary>
    /// <param name="line">The line.</param>
    /// <param name="key">The key setting the field.</param>
    /// <param name="link">The field.</param>
    /// <param name="nullIgnoresCase">Whether <c>null</c> is matched in any case, as the folder lower-cases the value first.</param>
    /// <param name="keywordType">The keyword type the form needs, for a field RobCo stores as a typed keyword index.</param>
    /// <param name="empties">Whether the folder empties the field on <c>null</c>; when not, <c>null</c> names no form and does nothing.</param>
    public static IEnumerable<Change> Read(RobCoLineReader line, string key, RecordLink link, bool nullIgnoresCase = false, string? keywordType = null, bool empties = true)
    {
        if (line.Text.Value(key) is not { } value)
        {
            return [];
        }
        if (empties && value.Equals("null", nullIgnoresCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
        {
            return [new SetLink(link, null)];
        }
        if (RobCoForms.Resolve(value, line.Modlist) is not { } form)
        {
            return [];
        }
        return (RecordLinks.Takes(link) is { } type ? line.Modlist.IsRecordType(form, type) : null) switch
        {
            null => line.UnmodelledActions(key),
            false => [],
            true when keywordType is not null && line.Modlist.KeywordType(form) != keywordType => line.UnmodelledActions(key),
            true => [new SetLink(link, form)],
        };
    }
}
