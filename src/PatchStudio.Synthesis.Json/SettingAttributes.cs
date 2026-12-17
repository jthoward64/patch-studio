// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json.Serialization;

namespace PatchStudio.Synthesis.Json;

/// <summary>Reads the attributes Synthesis shows settings by, found by name: patchers use Synthesis's own and Mutagen's, which those derive from.</summary>
internal static class SettingAttributes
{
    public static bool Has(this IAttributeProvider? member, string attribute) => All(member, attribute).Any();

    public static string? Text(this IAttributeProvider? member, string attribute, string property) =>
        All(member, attribute).Select(a => Value(a, property) as string).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

    public static int? Number(this IAttributeProvider? member, string attribute, string property) =>
        All(member, attribute).Select(a => Value(a, property) as int?).FirstOrDefault();

    public static IEnumerable<string> Texts(this Type type, string attribute, string property) =>
        Attribute.GetCustomAttributes(type).Where(a => Named(a, attribute)).Select(a => Value(a, property)).OfType<string>();

    private static IEnumerable<Attribute> All(IAttributeProvider? member, string attribute) => member?.GetAttributes(true).Where(a => Named(a, attribute)) ?? [];

    private static bool Named(Attribute attribute, string name)
    {
        for (var type = attribute.GetType(); type is not null; type = type.BaseType)
        {
            if (type.Name == name)
            {
                return true;
            }
        }
        return false;
    }

    private static object? Value(Attribute attribute, string property) => attribute.GetType().GetProperty(property)?.GetValue(attribute);
}
