// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Text.Json.Nodes;
using Mutagen.Bethesda.Json;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Records.Mapping;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using PatchStudio.Synthesis.Settings;

namespace PatchStudio.Synthesis.Json;

/// <summary>Describes what a patcher's settings take, from how Newtonsoft.Json reads them and the attributes Synthesis shows them by.</summary>
/// <param name="serializer">Reads and writes the settings.</param>
/// <param name="write">Gives an object's JSON.</param>
internal sealed class SettingTypes(JsonSerializer serializer, Func<object, string> write)
{
    private readonly Dictionary<Type, GroupType> _groups = [];

    /// <param name="type">The type.</param>
    /// <param name="member">The member holding it; null for none.</param>
    public SettingType Of(Type type, JsonProperty? member = null)
    {
        var bare = Nullable.GetUnderlyingType(type) ?? type;
        var nullable = bare != type;
        var contract = serializer.ContractResolver.ResolveContract(bare);
        var converter = member?.Converter ?? contract.Converter ?? serializer.Converters.FirstOrDefault(c => c.CanConvert(bare));
        if (bare.IsEnum && converter is StringEnumConverter names)
        {
            return new ChoiceType(Names(bare, names), nullable);
        }
        if (converter is LinkConverter or FormKeyJsonConverter && Linked(bare) is { } takes)
        {
            return new LinkType(takes);
        }
        if (converter is ModKeyJsonConverter)
        {
            return new PluginType();
        }
        if (converter is not null || bare.IsEnum || member?.ItemConverter is not null)
        {
            return new RawType();
        }
        return (Type.GetTypeCode(bare), contract) switch
        {
            (TypeCode.Boolean, _) when !nullable => new ToggleType(),
            (TypeCode.String, _) => new TextType(),
            (var code and >= TypeCode.SByte and <= TypeCode.Decimal, _) => new NumberType(code, nullable),
            (_, JsonArrayContract { IsMultidimensionalArray: false, CollectionItemType: { } item }) => List(Of(item), keyed: false),
            (_, JsonDictionaryContract { DictionaryValueType: { } value, DictionaryKeyType: { } key }) => Dictionary(key, Of(value)),
            (_, JsonObjectContract described) when !nullable && !bare.IsAbstract && bare != typeof(object) => Group(bare, described),
            _ => new RawType(),
        };
    }

    // the record type a link takes: any for a FormKey, none for a link whose JSON has to name the type
    private static Type? Linked(Type type) =>
        type == typeof(FormKey) ? typeof(IMajorRecordGetter)
        : type.GenericTypeArguments is [{ IsCollectible: false } record] ? GetterTypeMapping.Instance.TryGetGetterType(record, out var getter) ? getter : record
        : null;

    // one keyed by an enum has a setting for each value rather than entries to add
    private SettingType Dictionary(Type key, SettingType value) =>
        key == typeof(string) ? List(value, keyed: true)
        : !key.IsEnum ? new RawType()
        : new GroupType { Default = new JsonObject(), Members = [.. Names(key, new StringEnumConverter()).Select(n => new SettingMember(n, n, n, null, value, Unset(value)))] };

    // an entry only its JSON shows could be added but not filled in
    private static SettingType List(SettingType item, bool keyed) => item is RawType ? item : new ListType(item, keyed);

    // an object stays null until opened, since one can hold another of its own type without end
    private static JsonNode? Unset(SettingType type) => type is GroupType ? null : type.Blank;

    private IReadOnlyList<string> Names(Type type, StringEnumConverter names) => [.. Enum.GetValues(type).Cast<object>().Select(v => Text(names, v)).Distinct()];

    private GroupType Group(Type type, JsonObjectContract contract)
    {
        if (_groups.TryGetValue(type, out var known))
        {
            return known;
        }
        var group = _groups[type] = new GroupType { Default = Default(type) };
        var shown = contract.Properties.Where(Shown).OrderBy(p => p.AttributeProvider.Number("MaintainOrder", "Order") ?? int.MaxValue).ToList();
        var held = group.Default as JsonObject;
        group.Members =
        [
            .. shown.Select(p =>
            {
                var takes = Of(p.PropertyType!, p);
                return new SettingMember(
                    p.PropertyName!, p.UnderlyingName!, p.AttributeProvider.Text("SettingName", "Name"), Description(p.AttributeProvider), takes,
                    held is not null && held.TryGetPropertyValue(p.PropertyName!, out var value) ? value : Unset(takes));
            }),
        ];
        group.NamedBy = [.. type.Texts("ObjectNameMember", "Name").Select(n => shown.Find(p => p.UnderlyingName == n)?.PropertyName).OfType<string>()];
        return group;
    }

    private static bool Shown(JsonProperty property) =>
        property is { Ignored: false, Readable: true, Writable: true, PropertyName: not null, PropertyType: not null, UnderlyingName: not null }
        && !property.AttributeProvider.Has("Ignore");

    private static string? Description(IAttributeProvider? member) =>
        (member.Text("Tooltip", "Text"), member.Text("SynthesisDescription", "Text")) switch
        {
            ({ } tip, { } more) when tip != more => $"{tip}\n{more}",
            var (tip, more) => tip ?? more,
        };

    // a type that takes arguments, or fails without its patcher running, has none
    private JsonNode? Default(Type type)
    {
        try
        {
            return JsonNode.Parse(write(Activator.CreateInstance(type)!));
        }
        catch (Exception none) when (none is MissingMethodException or TargetInvocationException or JsonException)
        {
            return null;
        }
    }

    private string Text(StringEnumConverter names, object value)
    {
        using var text = new StringWriter();
        using var writer = new JsonTextWriter(text);
        names.WriteJson(writer, value, serializer);
        writer.Flush();
        return JsonNode.Parse(text.ToString())!.ToString();
    }
}
