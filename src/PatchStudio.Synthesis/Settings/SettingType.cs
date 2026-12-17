// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PatchStudio.Synthesis.Settings;

/// <summary>What a patcher's setting takes. Holds nothing of the patcher's own types, so keeping one does not keep the patcher loaded.</summary>
public abstract class SettingType
{
    /// <summary>What a new one holds when the patcher gives it no default; null for JSON's null.</summary>
    public abstract JsonNode? Blank { get; }
}

/// <summary>On or off.</summary>
public sealed class ToggleType : SettingType
{
    public override JsonNode? Blank => JsonValue.Create(false);
}

/// <summary>A line of text.</summary>
public sealed class TextType : SettingType
{
    public override JsonNode? Blank => JsonValue.Create("");
}

/// <summary>One of several choices.</summary>
/// <param name="choices">Each choice, as the JSON writes it.</param>
/// <param name="nullable">Whether it can be left without one.</param>
public sealed class ChoiceType(IReadOnlyList<string> choices, bool nullable) : SettingType
{
    public IReadOnlyList<string> Choices => choices;

    public bool Nullable => nullable;

    public override JsonNode? Blank => nullable || choices.Count == 0 ? null : JsonValue.Create(choices[0]);
}

/// <summary>A number of one of the runtime's types.</summary>
/// <param name="code">Which type.</param>
/// <param name="nullable">Whether it can be left empty.</param>
public sealed class NumberType(TypeCode code, bool nullable) : SettingType
{
    public bool Nullable => nullable;

    public bool Whole => code is not (TypeCode.Single or TypeCode.Double or TypeCode.Decimal);

    /// <summary>The least it can be set to; a floating point type reaches further than a decimal holds.</summary>
    public decimal Minimum => code switch
    {
        TypeCode.SByte => sbyte.MinValue,
        TypeCode.Int16 => short.MinValue,
        TypeCode.Int32 => int.MinValue,
        TypeCode.Int64 => long.MinValue,
        TypeCode.Byte or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64 => 0,
        _ => decimal.MinValue,
    };

    /// <summary>The most it can be set to.</summary>
    public decimal Maximum => code switch
    {
        TypeCode.SByte => sbyte.MaxValue,
        TypeCode.Byte => byte.MaxValue,
        TypeCode.Int16 => short.MaxValue,
        TypeCode.UInt16 => ushort.MaxValue,
        TypeCode.Int32 => int.MaxValue,
        TypeCode.UInt32 => uint.MaxValue,
        TypeCode.Int64 => long.MaxValue,
        TypeCode.UInt64 => ulong.MaxValue,
        _ => decimal.MaxValue,
    };

    public override JsonNode? Blank => nullable ? null : JsonValue.Create(0);

    /// <returns>The number; null for none, and for one a decimal does not hold, such as infinity or a float's largest.</returns>
    public decimal? Read(JsonNode? value)
    {
        if (Text(value) is not { } text || !decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }
        var kept = code switch
        {
            TypeCode.Single => (float)number == float.Parse(text, CultureInfo.InvariantCulture),
            TypeCode.Double => (double)number == double.Parse(text, CultureInfo.InvariantCulture),
            _ => true,
        };
        return kept ? number : null;
    }

    /// <summary>The number as the JSON writes it; null for none.</summary>
    public static string? Text(JsonNode? value) => value?.GetValueKind() switch
    {
        JsonValueKind.Number => value.ToJsonString(),
        JsonValueKind.String => value.GetValue<string>(),
        _ => null,
    };

    /// <summary>The number as JSON, rounded to what the type holds.</summary>
    public JsonNode Write(decimal number) => code switch
    {
        TypeCode.Single => JsonValue.Create((float)number),
        TypeCode.Double => JsonValue.Create((double)number),
        TypeCode.Decimal => JsonValue.Create(number),
        _ => JsonValue.Create(decimal.Truncate(number)),
    };
}

/// <summary>An object with settings of its own.</summary>
public sealed class GroupType : SettingType
{
    /// <summary>Its settings, in the order shown; set once while it is read, since a type can hold itself.</summary>
    public IReadOnlyList<SettingMember> Members { get; set; } = [];

    /// <summary>The keys of the members whose values name one among several.</summary>
    public IReadOnlyList<string> NamedBy { get; set; } = [];

    /// <summary>A new one's JSON; null when the patcher cannot make one without arguments.</summary>
    public JsonNode? Default { get; set; }

    public override JsonNode? Blank => Default?.DeepClone() ?? new JsonObject(Members.Select(m => KeyValuePair.Create(m.Key, m.Type is GroupType ? null : m.Type.Blank)));
}

/// <summary>A list, set or dictionary, as rows the user adds and removes.</summary>
/// <param name="item">What each holds.</param>
/// <param name="keyed">Whether each has a name of its own, as in a dictionary keyed by text.</param>
public sealed class ListType(SettingType item, bool keyed) : SettingType
{
    public SettingType Item => item;

    public bool Keyed => keyed;

    public override JsonNode? Blank => keyed ? new JsonObject() : new JsonArray();
}

/// <summary>A record, by its FormKey.</summary>
/// <param name="takes">Mutagen's getter interface for the records it takes, which several record types can share.</param>
public sealed class LinkType(Type takes) : SettingType
{
    public Type Takes => takes;

    public override JsonNode? Blank => null;

    /// <summary>The FormKey's text from its JSON, without the record type a link can carry after it; empty for none.</summary>
    public static string Text(JsonNode? value) => value?.ToString().Split('<')[0] is { } text && text != "Null" ? text : "";
}

/// <summary>A plugin, by its file name.</summary>
public sealed class PluginType : SettingType
{
    public override JsonNode? Blank => null;
}

/// <summary>Something only its JSON shows.</summary>
public sealed class RawType : SettingType
{
    public override JsonNode? Blank => null;
}

/// <summary>A setting of a group.</summary>
/// <param name="Key">Its name in the JSON.</param>
/// <param name="Name">Its name in the patcher's code.</param>
/// <param name="Label">What the patcher calls it; null when it only has its name.</param>
/// <param name="Description">What the patcher says of it.</param>
/// <param name="Type">What it takes.</param>
/// <param name="Default">What a new group holds of it.</param>
public sealed record SettingMember(string Key, string Name, string? Label, string? Description, SettingType Type, JsonNode? Default);
