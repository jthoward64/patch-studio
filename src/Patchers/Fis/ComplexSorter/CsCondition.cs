// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>One condition of a Complex Sorter rule, as <c>DynamicPatcher</c> checks it.</summary>
/// <param name="not">Whether it holds when its test fails.</param>
/// <param name="test">Its test on a record.</param>
internal sealed class CsCondition(bool not, Func<CsRecord, CsState, bool> test)
{
    private const string Setting = "$";

    public bool Holds(CsRecord record, CsState state) => not != test(record, state);

    /// <param name="text">The condition as written.</param>
    /// <param name="reading">The section it is in.</param>
    /// <returns>Null for a condition on something PatchStudio does not read on the section's record type.</returns>
    public static CsCondition? Parse(string text, CsReading reading)
    {
        var tokens = Tokens(text);
        var not = tokens is ["not", ..];
        if (not)
        {
            tokens.RemoveAt(0);
        }
        if (tokens is [var flag, ..] and ([_] or [_, "equals", "True"]) && flag.StartsWith(Setting, StringComparison.Ordinal))
        {
            return Switch(flag[1..], not, reading);
        }
        var recordType = reading.RecordType;
        var test = tokens switch
        {
            ["*"] => Of(_ => true),
            ["SPECIAL:IsArmor"] => Of(r => r.IsArmor),
            ["SPECIAL:recordHasHumanRace"] => Of(r => r.HasHumanRace),
            [var field, "exists"] => Exists(field, recordType),
            [var field, var op, var value] when field.StartsWith(Setting, StringComparison.Ordinal) => Valued(field[1..], op, value, reading),
            [var field, var op, var value] => Test(field, op, value, recordType),
            _ => null,
        };
        return test is null ? null : new CsCondition(not, test);
    }

    // [not] $setting: holds when the toggle is on, or off with not; an unknown setting holds neither way, as Complex Sorter drops the rule
    private static CsCondition? Switch(string name, bool not, CsReading reading)
    {
        if (reading.Settings is not { } settings)
        {
            return null;
        }
        var wanted = not ? "false" : "true";
        return new CsCondition(false, settings.GetValueOrDefault(name) is { } setting ? (_, s) => setting.Value(s.Settings) == wanted : (_, _) => false);
    }

    // $setting op value: the setting's value as text; an unknown one reads empty, as Complex Sorter leaves it a path the record lacks
    private static Func<CsRecord, CsState, bool>? Valued(string name, string op, string value, CsReading reading)
    {
        if (!CsCompare.Texts(op) || reading.Settings is not { } settings)
        {
            return null;
        }
        var setting = settings.GetValueOrDefault(name);
        return (_, s) => CsCompare.Test(op, Values(value), setting?.Value(s.Settings) ?? "");
    }

    private static Func<CsRecord, CsState, bool> Of(Func<CsRecord, bool> test) => (r, _) => test(r);

    private static Func<CsRecord, CsState, bool>? Exists(string field, string recordType)
    {
        var path = CsPath.Of(field);
        return path.ReadOn(recordType) ? (r, _) => path.Resolve(r) is not null : null;
    }

    private static Func<CsRecord, CsState, bool>? Test(string field, string op, string value, string recordType)
    {
        var values = Values(value);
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
        return CsCompare.Texts(op) && CsOperands.Text(field, recordType) is { } read ? (r, s) => CsCompare.Test(op, values, read(r, s)) : null;
    }

    // Delphi's DelimitedText reads an empty value as no values at all, so equals "" holds for nothing
    private static string[] Values(string value) => value.Length == 0 ? [] : value.Split('|');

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
