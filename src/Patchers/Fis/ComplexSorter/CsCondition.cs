// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>One condition of a Complex Sorter rule, as <c>DynamicPatcher</c> checks it.</summary>
internal sealed class CsCondition
{
    private static readonly HashSet<string> TextFields =
    [
        with(StringComparer.Ordinal),
        "EDID", "FULL", "DNAM - Data\\Animation Type", "INRD:link:EDID", "Record Header\\Record Flags\\Non-Playable", "SPECIAL:MasterESP",
        "SPECIAL:WinningOverrideESP", "SPECIAL:TagIdent",
    ];

    private static readonly HashSet<string> Counts = [with(StringComparer.Ordinal), "BP:flagsCount", "BPNotFace:flagsCount"];

    // head and face slots BPNotFace leaves out
    private static readonly HashSet<int> Face = [30, 31, 32, 46, 47, 48, 49, 50, 52];

    private readonly bool _not;
    private readonly string _field;
    private readonly string? _operator;
    private readonly string[] _values;

    private CsCondition(bool not, string field, string? op, string[] values) => (_not, _field, _operator, _values) = (not, field, op, values);

    /// <returns>Null for a condition on something PatchStudio does not read.</returns>
    public static CsCondition? Parse(string text)
    {
        var tokens = Tokens(text);
        var not = tokens is ["not", ..];
        if (not)
        {
            tokens.RemoveAt(0);
        }
        return tokens switch
        {
            ["*" or "SPECIAL:IsArmor"] => new CsCondition(not, tokens[0], null, []),
            [var field, "exists"] when field is "FULL" or "INRD" or "INRD - Instance Naming" => new CsCondition(not, field, "exists", []),
            [var field, var op, var value] when Supported(field, op) => new CsCondition(not, field, op, value.Split('|')),
            _ => null,
        };
    }

    /// <param name="item">The item.</param>
    /// <param name="ident">The tag ident found so far, for <c>SPECIAL:TagIdent</c>.</param>
    public bool Holds(CsItem item, string ident) => _not != Test(item, ident);

    private bool Test(CsItem item, string ident) => _field switch
    {
        "*" => true,
        "SPECIAL:IsArmor" => item.IsArmor,
        "FULL" when _operator == "exists" => item.Name.Length > 0,
        "INRD" or "INRD - Instance Naming" => item.NamingRule is not null,
        "KEYWORDS" => _values.Any(item.Keywords.Contains),
        "BP" when _operator == "hasFlag" => _values.Any(v => Slot(v) is { } slot && item.Slots.Contains(slot)),
        "BP" => item.Slots.Count(s => _values.Any(v => Slot(v) == s)) == item.Slots.Count,
        "BP:flagsCount" => Compare(item.Slots.Count.ToString(CultureInfo.InvariantCulture)),
        "BPNotFace:flagsCount" => Compare(item.Slots.Count(s => !Face.Contains(s)).ToString(CultureInfo.InvariantCulture)),
        _ => Compare(Text(item, ident)),
    };

    private string Text(CsItem item, string ident) => _field switch
    {
        "EDID" => item.EditorId,
        "FULL" => item.Name,
        "DNAM - Data\\Animation Type" => item.AnimationType,
        "INRD:link:EDID" => item.NamingRule ?? "",
        "Record Header\\Record Flags\\Non-Playable" => item.NonPlayable ? "1" : "",
        "SPECIAL:MasterESP" => item.Master,
        "SPECIAL:WinningOverrideESP" => item.Winner,
        _ => ident,
    };

    private bool Compare(string value) => _operator switch
    {
        "equals" => _values.Contains(value, StringComparer.OrdinalIgnoreCase),
        "contains" => _values.Any(v => value.Contains(v, StringComparison.OrdinalIgnoreCase)),
        "beginsWith" => _values.Any(v => value.StartsWith(v, StringComparison.Ordinal)),
        "endsWith" => _values.Any(v => value.EndsWith(v, StringComparison.Ordinal)),
        "numEquals" => Number(value) is { } n && Number(_values[0]) is { } m && n == m,
        "greaterThan" => Number(value) is { } n && Number(_values[0]) is { } m && n > m,
        _ => Number(value) is { } n && Number(_values[0]) is { } m && n < m,
    };

    // an empty value counts as 0
    private static double? Number(string text) =>
        text.Length == 0 ? 0 : double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;

    // "41 - [A] Torso" is slot 41
    private static int? Slot(string flag) =>
        int.TryParse(flag.AsSpan(0, Math.Max(0, flag.IndexOf(' ', StringComparison.Ordinal) is var space and >= 0 ? space : flag.Length)), NumberStyles.None, CultureInfo.InvariantCulture, out var slot)
            ? slot
            : null;

    private static bool Supported(string field, string op) => field switch
    {
        "KEYWORDS" => op is "equals" or "contains" or "beginsWith" or "endsWith" or "hasKeyword",
        "BP" => op is "hasFlag" or "hasOnlyFlags",
        _ when Counts.Contains(field) => op is "numEquals" or "greaterThan" or "lessThan" or "equals",
        _ when TextFields.Contains(field) => op is "equals" or "contains" or "beginsWith" or "endsWith" or "numEquals" or "greaterThan" or "lessThan",
        _ => false,
    };

    // words split on spaces outside quotes, the quotes dropped
    private static List<string> Tokens(string text)
    {
        var tokens = new List<string>();
        var current = new System.Text.StringBuilder();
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
