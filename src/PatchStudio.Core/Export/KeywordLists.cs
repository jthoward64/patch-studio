// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Export;

/// <summary>Adds and removes keywords on any keyworded record of either game.</summary>
internal static class KeywordLists
{
    public static bool IsKeyworded(IMajorRecord record) => KeywordType(record) is not null || KnownGames.Of(record).PropertyKeywords(record) is not null;

    public static void Add(IMajorRecord record, FormKey keyword)
    {
        if (KnownGames.Of(record).AddPropertyKeyword(record, keyword))
        {
            return;
        }
        var type = KeywordType(record)!;
        var list = List(record, type);
        if (!Contains(list, keyword))
        {
            list.Add(Activator.CreateInstance(typeof(FormLink<>).MakeGenericType(type), keyword));
        }
    }

    /// <summary>Puts one keyword where another was, keeping the list's order.</summary>
    public static void Replace(IMajorRecord record, FormKey old, FormKey keyword)
    {
        var game = KnownGames.Of(record);
        if (game.RemovePropertyKeyword(record, old))
        {
            game.AddPropertyKeyword(record, keyword);
            return;
        }
        var type = KeywordType(record)!;
        var list = List(record, type);
        var index = list.Cast<IFormLinkGetter>().ToList().FindIndex(l => l.FormKey == old);
        if (index < 0 || Contains(list, keyword))
        {
            Remove(record, old);
            Add(record, keyword);
            return;
        }
        list[index] = Activator.CreateInstance(typeof(FormLink<>).MakeGenericType(type), keyword);
    }

    public static void Remove(IMajorRecord record, FormKey keyword)
    {
        if (KnownGames.Of(record).RemovePropertyKeyword(record, keyword))
        {
            return;
        }
        var list = List(record, KeywordType(record)!);
        foreach (var link in list.Cast<IFormLinkGetter>().Where(l => l.FormKey == keyword).ToList())
        {
            list.Remove(link);
        }
    }

    private static readonly ConcurrentDictionary<Type, Type?> KeywordTypes = new();
    private static readonly ConcurrentDictionary<Type, PropertyInfo> Lists = new();

    // the TKeyword of the record's IKeyworded<TKeyword>
    private static Type? KeywordType(IMajorRecord record) =>
        KeywordTypes.GetOrAdd(record.GetType(), static type => type.GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IKeyworded<>))
            ?.GetGenericArguments()[0]);

    private static IList List(IMajorRecord record, Type keyword)
    {
        var property = Lists.GetOrAdd(keyword, static k => typeof(IKeyworded<>).MakeGenericType(k).GetProperty(nameof(IKeyworded<>.Keywords))!);
        if (property.GetValue(record) is not IList list)
        {
            list = (IList)Activator.CreateInstance(property.PropertyType)!;
            property.SetValue(record, list);
        }
        return list;
    }

    private static bool Contains(IList list, FormKey keyword) => list.Cast<IFormLinkGetter>().Any(l => l.FormKey == keyword);
}
