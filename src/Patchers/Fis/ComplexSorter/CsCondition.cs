// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>One condition of a Complex Sorter rule, as <c>DynamicPatcher</c> checks it.</summary>
/// <param name="not">Whether it holds when its test fails.</param>
/// <param name="test">Its test on a record, given the tag ident found so far.</param>
internal sealed class CsCondition(bool not, Func<CsRecord, string, bool> test)
{
    /// <param name="record">The record.</param>
    /// <param name="ident">The tag ident found so far, for <c>SPECIAL:TagIdent</c>.</param>
    public bool Holds(CsRecord record, string ident) => not != test(record, ident);

    /// <param name="text">The condition as written.</param>
    /// <param name="recordType">The signature of the records its section sorts, or <see cref="CsPath.AnyType"/>.</param>
    /// <returns>Null for a condition on something PatchStudio does not read on that record type.</returns>
    public static CsCondition? Parse(string text, string recordType)
    {
        var tokens = Tokens(text);
        var not = tokens is ["not", ..];
        if (not)
        {
            tokens.RemoveAt(0);
        }
        var test = tokens switch
        {
            ["*"] => Of(_ => true),
            ["SPECIAL:IsArmor"] => Of(r => r.IsArmor),
            ["SPECIAL:recordHasHumanRace"] => Of(r => r.HasHumanRace),
            [var field, "exists"] => Exists(field, recordType),
            [var field, var op, var value] => Test(field, op, value, recordType),
            _ => null,
        };
        return test is null ? null : new CsCondition(not, test);
    }

    private static Func<CsRecord, string, bool>? Of(Func<CsRecord, bool> test) => (r, _) => test(r);

    private static Func<CsRecord, string, bool>? Exists(string field, string recordType)
    {
        var path = CsPath.Of(field);
        return path.ReadOn(recordType) ? (r, _) => path.Resolve(r) is not null : null;
    }

    private static Func<CsRecord, string, bool>? Test(string field, string op, string value, string recordType)
    {
        var values = value.Split('|');
        if (op is "hasFlag" or "hasOnlyFlags")
        {
            // values may also be split by commas
            var flags = value.Split('|', ',');
            return CsOperands.Flags(field, recordType) is { } path
                ? (r, _) => path.Resolve(r) is { Field: CsFlagsField bits } set
                    ? bits.Matching(set.Value, flags) is var matching && (op == "hasFlag" ? matching > 0 : matching == CsFlagsField.SetCount(set.Value))
                    : op == "hasOnlyFlags"
                : null;
        }
        if (op == "hasKeyword")
        {
            return CsOperands.Keywords(field, recordType) is { } keywords ? (r, _) => Any(keywords(r), values) : null;
        }
        if (CsOperands.Names(field, recordType) is { } names)
        {
            return CsCompare.Lists(op) ? (r, _) => Any(names(r), values) : null;
        }
        return CsCompare.Texts(op) && CsOperands.Text(field, recordType) is { } read ? (r, ident) => CsCompare.Test(op, values, read(r, ident)) : null;
    }

    private static bool Any(IEnumerable<string> names, string[] values) => names.Any(n => values.Contains(n, StringComparer.OrdinalIgnoreCase));

    // words split on spaces outside quotes, the quotes dropped
    private static List<string> Tokens(string text)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        var any = false;
        foreach (var c in text.Trim())
        {
            if (c == '"')
            {
                quoted = !quoted;
                any = true;
            }
            else if (c == ' ' && !quoted)
            {
                if (any)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                    any = false;
                }
            }
            else
            {
                current.Append(c);
                any = true;
            }
        }
        if (any)
        {
            tokens.Add(current.ToString());
        }
        return tokens;
    }
}
