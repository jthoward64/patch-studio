// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Text.Json.Nodes;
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
    /// <param name="own">The converter the member holding it names; null for none.</param>
    public SettingType Of(Type type, JsonConverter? own = null)
    {
        var bare = Nullable.GetUnderlyingType(type) ?? type;
        var nullable = bare != type;
        var contract = serializer.ContractResolver.ResolveContract(bare);
        var converter = own ?? contract.Converter ?? serializer.Converters.FirstOrDefault(c => c.CanConvert(bare));
        if (bare.IsEnum && converter is StringEnumConverter names)
        {
            return new ChoiceType([.. Enum.GetValues(bare).Cast<object>().Select(v => Text(names, v)).Distinct()], nullable);
        }
        if (converter is not null || bare.IsEnum)
        {
            return new RawType();
        }
        return Type.GetTypeCode(bare) switch
        {
            TypeCode.Boolean when !nullable => new ToggleType(),
            TypeCode.String => new TextType(),
            >= TypeCode.SByte and <= TypeCode.Decimal and var code => new NumberType(code, nullable),
            _ when contract is JsonObjectContract described && !nullable && bare is { IsAbstract: false } && bare != typeof(object) => Group(bare, described),
            _ => new RawType(),
        };
    }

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
                var takes = Of(p.PropertyType!, p.Converter);
                return new SettingMember(
                    p.PropertyName!, p.UnderlyingName!, p.AttributeProvider.Text("SettingName", "Name"), Description(p.AttributeProvider), takes,
                    held is not null && held.TryGetPropertyValue(p.PropertyName!, out var value) ? value : takes.Blank);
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
