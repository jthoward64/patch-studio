// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Games.Fallout4;

/// <summary>A Fallout 4 object mod's keywords: the forms its Keywords properties add. Properties that remove keywords are left as they are.</summary>
internal static class ObjectModKeywords
{
    /// <summary>Whether records with this Mutagen getter interface are object mods with Keywords properties.</summary>
    public static bool On(Type getter) =>
        getter.IsAssignableTo(typeof(IWeaponModificationGetter)) || getter.IsAssignableTo(typeof(IArmorModificationGetter)) || getter.IsAssignableTo(typeof(INpcModificationGetter));

    /// <returns>The keywords; null for a record that is not an object mod with Keywords properties.</returns>
    public static IReadOnlySet<FormKey>? Of(IMajorRecordGetter record) => record switch
    {
        IWeaponModificationGetter mod => Added(mod.Properties, Weapon.Property.Keywords),
        IArmorModificationGetter mod => Added(mod.Properties, Armor.Property.Keywords),
        INpcModificationGetter mod => Added(mod.Properties, Npc.Property.Keywords),
        _ => null,
    };

    /// <returns>Whether the record is an object mod, which now adds the keyword.</returns>
    public static bool Add(IMajorRecord record, FormKey keyword) => record switch
    {
        IWeaponModification mod => Add(mod.Properties, Weapon.Property.Keywords, keyword),
        IArmorModification mod => Add(mod.Properties, Armor.Property.Keywords, keyword),
        INpcModification mod => Add(mod.Properties, Npc.Property.Keywords, keyword),
        _ => false,
    };

    /// <returns>Whether the record is an object mod, which no longer adds the keyword.</returns>
    public static bool Remove(IMajorRecord record, FormKey keyword) => record switch
    {
        IWeaponModification mod => Remove(mod.Properties, Weapon.Property.Keywords, keyword),
        IArmorModification mod => Remove(mod.Properties, Armor.Property.Keywords, keyword),
        INpcModification mod => Remove(mod.Properties, Npc.Property.Keywords, keyword),
        _ => false,
    };

    private static HashSet<FormKey> Added<T>(IEnumerable<IAObjectModPropertyGetter<T>> properties, T keywords)
        where T : struct, Enum =>
        [.. properties.Where(p => Adds(p, keywords)).Select(p => ((IObjectModFormLinkIntPropertyGetter<T>)p).Record.FormKey)];

    private static bool Add<T>(IList<AObjectModProperty<T>> properties, T keywords, FormKey keyword)
        where T : struct, Enum
    {
        if (!Added(properties, keywords).Contains(keyword))
        {
            properties.Add(new ObjectModFormLinkIntProperty<T>
            {
                Property = keywords,
                Record = new FormLink<IFallout4MajorRecordGetter>(keyword),
                FunctionType = ObjectModProperty.FormLinkFunctionType.Add,
            });
        }
        return true;
    }

    private static bool Remove<T>(IList<AObjectModProperty<T>> properties, T keywords, FormKey keyword)
        where T : struct, Enum
    {
        foreach (var property in properties.Where(p => Adds(p, keywords) && ((IObjectModFormLinkIntPropertyGetter<T>)p).Record.FormKey == keyword).ToList())
        {
            properties.Remove(property);
        }
        return true;
    }

    private static bool Adds<T>(IAObjectModPropertyGetter<T> property, T keywords)
        where T : struct, Enum =>
        property is IObjectModFormLinkIntPropertyGetter<T> { FunctionType: ObjectModProperty.FormLinkFunctionType.Add } link && link.Property.Equals(keywords);
}
