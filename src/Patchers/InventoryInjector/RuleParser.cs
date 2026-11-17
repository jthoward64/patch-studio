// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>Reads a rule as <c>RuleParser.cpp</c>, <c>PropertyParser.cpp</c> and <c>CustomDataParser.cpp</c> do.</summary>
internal static class RuleParser
{
    /// <returns>Null when the rule has no match or no data, as <c>Rule::Validate</c> drops it.</returns>
    public static InjectorRule? Parse(JsonElement rule, string file, int index, Func<string, bool> iconExists)
    {
        if (rule.ValueKind != JsonValueKind.Object
            || !rule.TryGetProperty("match", out var match) || match.ValueKind != JsonValueKind.Object
            || !rule.TryGetProperty("assign", out var assign) || assign.ValueKind != JsonValueKind.Object)
        {
            return null;
        }
        var formTypeName = match.TryGetProperty("formType", out var type) && type.ValueKind == JsonValueKind.String ? type.GetString()! : "";
        var formType = Lookups.FormTypes.GetValueOrDefault(formTypeName);

        // jsoncpp lists members in ordinal order, and a later one replaces an earlier one of the same name
        var matches = new Dictionary<string, IMatch>(StringComparer.Ordinal);
        foreach (var (name, spec) in Members(match))
        {
            Parse(name, spec, formType, matches);
        }
        var data = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (name, value) in Members(assign))
        {
            Assign(name, value, formType, data);
        }
        if (data.GetValueOrDefault("iconSource") is { } source)
        {
            if (source is not string path || !iconExists(path))
            {
                data.Remove("iconSource");
                data.Remove("iconLabel");
            }
        }
        else if (data.ContainsKey("iconLabel"))
        {
            data["iconSource"] = Undefined.Value;
        }
        if (matches.Count == 0 || data.Count == 0)
        {
            return null;
        }
        return new InjectorRule(file, index, matches, data)
        {
            FormTypes = matches.GetValueOrDefault("formType") switch
            {
                EqualsMatch { Expected: double one } => [one],
                AnyOfMatch any => any.Matches.OfType<EqualsMatch>().Select(m => m.Expected).OfType<double>().ToHashSet(),
                null => null,
                _ => [],
            },
        };
    }

    private static IEnumerable<(string Name, JsonElement Value)> Members(JsonElement element) =>
        element.EnumerateObject()
            .Where(p => p.Name.Length > 0 && p.Name[0] != '$')
            .GroupBy(p => p.Name, StringComparer.Ordinal)
            .Select(g => (g.Key, g.Last().Value))
            .OrderBy(p => p.Key, StringComparer.Ordinal);

    // PropertyParser::Parse, with each property's own string and number parsing
    private static void Parse(string name, JsonElement spec, double formType, IDictionary<string, IMatch> into)
    {
        switch (spec.ValueKind)
        {
            case JsonValueKind.String:
                Add(String(name, spec.GetString()!, formType), into);
                break;
            case JsonValueKind.Number:
                Add(Number(name, spec.GetDouble()), into);
                break;
            case JsonValueKind.True or JsonValueKind.False:
                into[name] = new EqualsMatch(spec.GetBoolean());
                break;
            case JsonValueKind.Array:
                foreach (var item in spec.EnumerateArray())
                {
                    Parse(name, item, formType, into);
                }
                break;
            case JsonValueKind.Object:
                // AnyOfProperty keeps every alternative and is stored under the property's own name
                if (spec.TryGetProperty("anyOf", out var anyOf) && anyOf.ValueKind == JsonValueKind.Array)
                {
                    var alternatives = new List<IMatch>();
                    foreach (var item in anyOf.EnumerateArray())
                    {
                        var one = new Dictionary<string, IMatch>(StringComparer.Ordinal);
                        Parse(name, item, formType, one);
                        alternatives.AddRange(one.Values);
                    }
                    into[name] = new AnyOfMatch(alternatives);
                }
                double? min = spec.TryGetProperty("min", out var low) && low.ValueKind == JsonValueKind.Number ? low.GetDouble() : null;
                double? max = spec.TryGetProperty("max", out var high) && high.ValueKind == JsonValueKind.Number ? high.GetDouble() : null;
                if (min is not null || max is not null)
                {
                    into[name] = new RangeMatch(min, max);
                }
                break;
            case JsonValueKind.Null:
                into[name] = new EqualsMatch(Undefined.Value);
                break;
            case JsonValueKind.Undefined:
                break;
            default:
                break;
        }
    }

    private static void Add((string Member, IMatch Match) parsed, IDictionary<string, IMatch> into) => into[parsed.Member] = parsed.Match;

    private static (string, IMatch) String(string name, string value, double formType) => name switch
    {
        "formType" => (name, new EqualsMatch(Lookups.FormTypes.TryGetValue(value, out var type) ? type : -1d)),
        "formId" => (name, new FormMatch(Form(value))),
        "keywords" or "effectKeywords" => (name, new KeywordMatch(value)),
        "weightClass" => (name, Enum(Lookups.WeightClasses, value)),
        "weaponType" => (name, Enum(Lookups.AnimationTypes, value)),
        "subType" when formType == 26 => (name, Enum(Lookups.EquipTypes, value)),
        "subType" when formType == 41 => (name, Enum(Lookups.WeaponTypes, value)),
        _ => (name, new EqualsMatch(value)),
    };

    private static (string, IMatch) Number(string name, double value) => name switch
    {
        "parts" => ("partMask", new BitfieldMatch(1u << ((int)value - 30))),
        "mainPart" => ("partMask", new MainPartMatch(1u << ((int)value - 30))),
        "formId" => (name, new RuntimeIdMatch(value)),
        _ => (name, new EqualsMatch(value)),
    };

    // EnumParser: a known name, Other for no value, else the string itself
    private static EqualsMatch Enum(Dictionary<string, double> lookup, string value) =>
        lookup.TryGetValue(value, out var number) ? new EqualsMatch(number)
        : value.Equals("Other", StringComparison.OrdinalIgnoreCase) ? new EqualsMatch(Undefined.Value)
        : new EqualsMatch(value);

    // CustomDataParser and its subtype, weight class and icon colour overrides
    private static void Assign(string name, JsonElement value, double formType, Dictionary<string, object> into)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.True or JsonValueKind.False:
                into[name] = value.GetBoolean();
                break;
            case JsonValueKind.Number:
                into[name] = value.GetDouble();
                break;
            case JsonValueKind.String:
                var text = value.GetString()!;
                var (lookup, displays) = name switch
                {
                    "subType" when formType == 26 => (Lookups.EquipTypes, Lookups.ArmorSubTypeDisplays),
                    "subType" when formType == 41 => (Lookups.WeaponTypes, Lookups.WeaponSubTypeDisplays),
                    // WeightClassParser reads the equip type names
                    "weightClass" => (Lookups.EquipTypes, Lookups.ArmorSubTypeDisplays),
                    _ => (null, null),
                };
                if (name == "iconColor")
                {
                    into[name] = (double)Color(text);
                }
                else if (lookup is not null && lookup.TryGetValue(text, out var number))
                {
                    into[name] = number;
                    if (displays!.TryGetValue(text, out var display))
                    {
                        into[name == "subType" ? "subTypeDisplay" : "weightClassDisplay"] = display;
                    }
                }
                else
                {
                    into[name] = text;
                }
                break;
            case JsonValueKind.Undefined:
                break;
            case JsonValueKind.Object:
                break;
            case JsonValueKind.Array:
                break;
            case JsonValueKind.Null:
                break;
            default:
                break;
        }
    }

    private static FormKey? Form(string value)
    {
        var bar = value.IndexOf('|', StringComparison.Ordinal);
        if (bar < 0 || !ModKey.TryFromFileName(value[..bar], out var plugin))
        {
            return null;
        }
        var id = value[(bar + 1)..].Trim();
        id = id.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? id[2..] : id;
        return uint.TryParse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var number) ? new FormKey(plugin, number & 0xFFFFFF) : null;
    }

    private static uint Color(string hex)
    {
        var digits = hex.StartsWith('#', StringComparison.Ordinal) ? hex[1..] : hex;
        return uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var color) ? color : 0;
    }
}
