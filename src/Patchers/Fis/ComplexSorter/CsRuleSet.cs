// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A section of rules: matching rules of actions apply theirs and the set goes on, until one ends it or a rule gives a tag ident.</summary>
/// <param name="File">The file it comes from, relative to the data folder.</param>
/// <param name="Plugin">The ID of the plugin it comes from; empty for a mod's own rule file.</param>
/// <param name="Rules">Its rules PatchStudio can apply, in order.</param>
internal sealed record CsRuleSet(string File, string Plugin, IReadOnlyList<CsRule> Rules)
{
    /// <summary>
    /// The ident of the first matching rule giving one, or of a <c>FindCustomTag</c> finding one, as <c>DynamicPatcher.processRuleset</c> finds it;
    /// null when none does or an <c>EndRuleset</c> comes first.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="state">What the conditions read besides it.</param>
    /// <param name="applied">Takes the changes of the rules of actions that match before then, with this set.</param>
    public string? Decide(CsRecord record, CsState state, ICollection<(CsEdit Edit, CsRuleSet Set)>? applied = null)
    {
        foreach (var rule in Rules)
        {
            if (!rule.Matches(record, state))
            {
                continue;
            }
            if (rule.Actions.Count == 0)
            {
                return rule.Ident;
            }
            foreach (var action in rule.Actions)
            {
                if (action is CsEndRuleset)
                {
                    return null;
                }
                if (action is CsFindTag find && find.Find(record, state) is { } found)
                {
                    return found;
                }
                if (action is CsEdit edit)
                {
                    applied?.Add((edit, this));
                }
            }
        }
        return null;
    }

    /// <summary>The changes its rules make.</summary>
    public IEnumerable<CsEdit> Edits => Rules.SelectMany(r => r.Actions).OfType<CsEdit>();

    /// <param name="file">The file.</param>
    /// <param name="plugin">The plugin's ID; empty for a mod's own rule file.</param>
    /// <param name="lines">The section's lines.</param>
    /// <param name="reading">What reading its rules needs.</param>
    /// <param name="skipped">Counts the rules left out.</param>
    public static CsRuleSet Read(string file, string plugin, IReadOnlyList<(string Key, string Value)> lines, CsReading reading, ref int skipped)
    {
        var rules = new List<CsRule>();
        foreach (var (key, value) in lines)
        {
            if (CsRule.Parse(key, value, reading) is { } rule)
            {
                rules.Add(rule);
            }
            else
            {
                skipped++;
            }
        }
        return new CsRuleSet(file, plugin, rules);
    }
}
