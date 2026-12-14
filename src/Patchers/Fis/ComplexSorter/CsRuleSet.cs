// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A section of rules, the first matching one deciding.</summary>
/// <param name="File">The file it comes from, relative to the data folder.</param>
/// <param name="Rules">Its rules PatchStudio can apply, in order.</param>
internal sealed record CsRuleSet(string File, IReadOnlyList<CsRule> Rules)
{
    /// <summary>The ident of the first rule that matches; null when none does.</summary>
    public string? Decide(CsRecord record, string ident) => Rules.FirstOrDefault(r => r.Matches(record, ident))?.Ident;

    /// <param name="file">The file.</param>
    /// <param name="lines">The section's lines.</param>
    /// <param name="recordType">The signature of the records it sorts, or <see cref="CsPath.AnyType"/>.</param>
    /// <param name="skipped">Counts the rules left out.</param>
    public static CsRuleSet Read(string file, IReadOnlyList<(string Key, string Value)> lines, string recordType, ref int skipped)
    {
        var rules = new List<CsRule>();
        foreach (var (key, value) in lines)
        {
            if (CsRule.Parse(key, value, recordType) is { } rule)
            {
                rules.Add(rule);
            }
            else
            {
                skipped++;
            }
        }
        return new CsRuleSet(file, rules);
    }
}
