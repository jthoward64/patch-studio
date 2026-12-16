// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A rule line: conditions, all of which must hold, and the tag ident it gives or the actions it applies.</summary>
/// <param name="Conditions">The conditions.</param>
/// <param name="Ident">The tag ident; empty for none, and for a rule of actions.</param>
/// <param name="Actions">Its <c>SPECIAL:</c> actions, in order; none for a rule giving a tag ident, which is final.</param>
internal sealed record CsRule(IReadOnlyList<CsCondition> Conditions, string Ident, IReadOnlyList<CsAction> Actions)
{
    private const string Special = "SPECIAL:";

    /// <summary>Its line in its file, from 1; 0 when not known.</summary>
    public int Line { get; init; }

    /// <param name="conditions">The conditions as written.</param>
    /// <param name="ident">The tag ident or the actions as written.</param>
    /// <param name="reading">The section it is in.</param>
    /// <returns>Null for a rule PatchStudio cannot apply whole: a condition it does not read, or an action it does not apply.</returns>
    public static CsRule? Parse(string conditions, string ident, CsReading reading)
    {
        var parsed = TopLevel(conditions).Select(c => CsCondition.Parse(c, reading)).ToList();
        if (parsed.Contains(null))
        {
            return null;
        }
        // a plugin's PluginScript: value is a script, as CSPluginSystem._preparseShortPluginNotation reads it, which PatchStudio does not run
        if (reading.Settings is not null && ident.Replace(":PluginScript:", "", StringComparison.Ordinal).Contains("PluginScript:", StringComparison.Ordinal))
        {
            return null;
        }
        if (!ident.Contains(Special, StringComparison.Ordinal))
        {
            return new CsRule([.. parsed.OfType<CsCondition>()], ident.Trim(), []);
        }
        // every part of a value naming an action is one, split as Delphi's CommaText splits
        var actions = CsNames.Split(ident.Trim(), ',').Select(a => CsAction.Parse(a, reading)).ToList();
        return actions.Contains(null) ? null : new CsRule([.. parsed.OfType<CsCondition>()], "", [.. actions.OfType<CsAction>()]);
    }

    public bool Matches(CsRecord record, CsState state) => Conditions.All(c => c.Holds(record, state));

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
