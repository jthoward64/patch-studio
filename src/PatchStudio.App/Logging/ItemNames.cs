// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Reflection;

namespace PatchStudio.Logging;

/// <summary>Names the items shown in lists, grids and tabs for the log.</summary>
internal static class ItemNames
{
    private const int Listed = 3;

    private static readonly string[] Names = ["Title", "Name", "Label", "Header", "Text", "EditorId", "Id"];

    private static readonly Dictionary<Type, (PropertyInfo? Name, PropertyInfo? Key)> Properties = [];

    /// <returns>The first few items' names, then how many more there are.</returns>
    public static string Of(IList items)
    {
        var named = items.Cast<object?>().Take(Listed).Select(Of);
        var listed = string.Join(", ", named);
        return items.Count > Listed ? $"{listed} and {items.Count - Listed} more" : listed;
    }

    /// <returns>A string or value as is; else its name and form key when it has them, else its type.</returns>
    public static string Of(object? item)
    {
        switch (item)
        {
            case null:
                return "nothing";
            case string s:
                return $"'{s}'";
            case Enum or IFormattable:
                return item.ToString() ?? "";
            default:
                break;
        }
        var type = item.GetType();
        if (!Properties.TryGetValue(type, out var found))
        {
            found = (Names.Select(n => type.GetProperty(n, typeof(string))).FirstOrDefault(p => p is not null), type.GetProperty("FormKey", typeof(string)));
            Properties[type] = found;
        }
        var name = found.Name?.GetValue(item) as string;
        var key = found.Key?.GetValue(item) as string;
        return (name, key) switch
        {
            ({ Length: > 0 }, { Length: > 0 }) => $"'{name}' [{key}]",
            ({ Length: > 0 }, _) => $"'{name}'",
            (_, { Length: > 0 }) => $"[{key}]",
            _ => type.Name,
        };
    }
}
