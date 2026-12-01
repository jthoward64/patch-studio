// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace PatchStudio.Logging;

/// <summary>Names the items shown in lists, grids and tabs for the log.</summary>
internal static class ItemNames
{
    private const int Listed = 3;

    private static readonly string[] Names = ["Title", "Name", "Label", "Header", "Text", "EditorId", "Id"];

    // read from whichever thread logs, as a request failing in the background does
    private static readonly ConcurrentDictionary<Type, (PropertyInfo? Name, PropertyInfo? Key)> Properties = new();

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
        var (nameProperty, keyProperty) = Properties.GetOrAdd(type, t => (Names.Select(n => t.GetProperty(n, typeof(string))).FirstOrDefault(p => p is not null), t.GetProperty("FormKey", typeof(string))));
        var name = nameProperty?.GetValue(item) as string;
        var key = keyProperty?.GetValue(item) as string;
        return (name, key) switch
        {
            ({ Length: > 0 }, { Length: > 0 }) => $"'{name}' [{key}]",
            ({ Length: > 0 }, _) => $"'{name}'",
            (_, { Length: > 0 }) => $"[{key}]",
            _ => type.Name,
        };
    }
}
