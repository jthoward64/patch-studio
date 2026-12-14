// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A rule line: conditions, all of which must hold, and the tag ident it gives.</summary>
/// <param name="Conditions">The conditions.</param>
/// <param name="Ident">The tag ident; empty for none.</param>
internal sealed record CsRule(IReadOnlyList<CsCondition> Conditions, string Ident)
{
    /// <param name="conditions">The conditions as written.</param>
    /// <param name="ident">The tag ident as written.</param>
    /// <param name="recordType">The signature of the records its section sorts, or <see cref="CsPath.AnyType"/>.</param>
    /// <returns>Null for a rule PatchStudio cannot apply whole: a condition it does not read, a plugin setting, or a special action.</returns>
    public static CsRule? Parse(string conditions, string ident, string recordType)
    {
        if (conditions.Contains('$', StringComparison.Ordinal) || ident.Contains("SPECIAL:", StringComparison.Ordinal))
        {
            return null;
        }
        var parsed = TopLevel(conditions).Select(c => CsCondition.Parse(c, recordType)).ToList();
        return parsed.Contains(null) ? null : new CsRule([.. parsed.OfType<CsCondition>()], ident.Trim());
    }

    public bool Matches(CsRecord record, string ident) => Conditions.All(c => c.Holds(record, ident));

    // commas outside quotes
    private static IEnumerable<string> TopLevel(string text)
    {
        var start = 0;
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '"')
            {
                quoted = !quoted;
            }
            else if (text[i] == ',' && !quoted)
            {
                yield return text[start..i];
                start = i + 1;
            }
        }
        yield return text[start..];
    }
}
