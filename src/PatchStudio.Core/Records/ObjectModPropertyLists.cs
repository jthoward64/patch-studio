// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using static Mutagen.Bethesda.Fallout4.ObjectModProperty;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Core.Records;

/// <summary>A Fallout 4 object mod's properties as <see cref="ObjectModProperty"/> values; those adding keywords are its keywords (<see cref="ObjectModKeywords"/>).</summary>
internal static class ObjectModPropertyLists
{
    /// <returns>The properties, in order; null for a record that is not a weapon, armor or NPC mod.</returns>
    public static IReadOnlyList<ObjectModProperty>? Of(IMajorRecordGetter record) => record switch
    {
        IWeaponModificationGetter mod => Read(mod.Properties),
        IArmorModificationGetter mod => Read(mod.Properties),
        INpcModificationGetter mod => Read(mod.Properties),
        _ => null,
    };

    /// <returns>The property names a mod of the record's type takes; empty for other records.</returns>
    public static IReadOnlyList<string> Names(IMajorRecordGetter record) => record switch
    {
        IWeaponModificationGetter => Enum.GetNames<Weapon.Property>(),
        IArmorModificationGetter => Enum.GetNames<Armor.Property>(),
        INpcModificationGetter => Enum.GetNames<Npc.Property>(),
        _ => [],
    };

    /// <summary>Whether the record is a mod that can carry the property: a name its target takes, a function its kind of value allows, and a form only for a form value (which may be empty, as a placeholder).</summary>
    public static bool CanCarry(IMajorRecordGetter record, ObjectModProperty property) =>
        Names(record).Contains(property.Name) && Functions(property.Type).Contains(property.Function) && !IsKeyword(property)
        && (property.Type is ObjectModValueType.FormInt or ObjectModValueType.FormFloat || property.Form is null);

    /// <summary>The functions a kind of value takes.</summary>
    public static IReadOnlyList<ObjectModFunction> Functions(ObjectModValueType type) => type switch
    {
        ObjectModValueType.Bool => [ObjectModFunction.Set, ObjectModFunction.And, ObjectModFunction.Or],
        ObjectModValueType.Enum => [ObjectModFunction.Set],
        ObjectModValueType.FormInt => [ObjectModFunction.Set, ObjectModFunction.Add, ObjectModFunction.Remove],
        _ => [ObjectModFunction.Set, ObjectModFunction.Add, ObjectModFunction.MultAndAdd],
    };

    /// <summary>Takes properties off the mod, one equal to each, then adds others after its own.</summary>
    public static void Change(IMajorRecord record, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added)
    {
        switch (record)
        {
            case IWeaponModification mod:
                Change(mod.Properties, removed, added);
                break;
            case IArmorModification mod:
                Change(mod.Properties, removed, added);
                break;
            case INpcModification mod:
                Change(mod.Properties, removed, added);
                break;
            default:
                throw new ArgumentException($"{record.GetType().Name} has no object mod properties", nameof(record));
        }
    }

    // a keyword added is a keyword of the mod, not a property
    private static bool IsKeyword(ObjectModProperty property) =>
        property is { Name: "Keywords", Type: ObjectModValueType.FormInt, Function: ObjectModFunction.Add };

    private static List<ObjectModProperty> Read<T>(IEnumerable<IAObjectModPropertyGetter<T>> properties)
        where T : struct, Enum =>
        [.. properties.Select(p => Value(p)).OfType<ObjectModProperty>().Where(p => !IsKeyword(p))];

    private static void Change<T>(IList<AObjectModProperty<T>> properties, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added)
        where T : struct, Enum
    {
        foreach (var gone in removed)
        {
            if (properties.FirstOrDefault(p => Value(p) == gone) is { } property)
            {
                properties.Remove(property);
            }
        }
        foreach (var property in added)
        {
            properties.Add(Create<T>(property));
        }
    }

    private static ObjectModProperty? Value<T>(IAObjectModPropertyGetter<T> property)
        where T : struct, Enum
    {
        var name = property.Property.ToString();
        return property switch
        {
            IObjectModIntPropertyGetter<T> p => new(name, ObjectModValueType.WholeNumber, Of(p.FunctionType), p.Value, p.Value2),
            IObjectModFloatPropertyGetter<T> p => new(name, ObjectModValueType.Number, Of(p.FunctionType), p.Value, p.Value2),
            IObjectModBoolPropertyGetter<T> p => new(name, ObjectModValueType.Bool, Of(p.FunctionType), p.Value ? 1 : 0, p.Value2 ? 1 : 0),
            IObjectModEnumPropertyGetter<T> p => new(name, ObjectModValueType.Enum, ObjectModFunction.Set, p.EnumIntValue),
            IObjectModFormLinkIntPropertyGetter<T> p => new(name, ObjectModValueType.FormInt, Of(p.FunctionType), p.Value, 0, Form(p.Record)),
            IObjectModFormLinkFloatPropertyGetter<T> p => new(name, ObjectModValueType.FormFloat, Of(p.FunctionType), p.Value, 0, Form(p.Record)),
            _ => null,
        };
    }

    // an empty placeholder reads as the null form
    private static FormKey? Form(IFormLinkGetter link) => link.FormKey.IsNull ? null : link.FormKey;

    private static AObjectModProperty<T> Create<T>(ObjectModProperty property)
        where T : struct, Enum
    {
        var name = Enum.Parse<T>(property.Name);
        var form = new FormLink<IFallout4MajorRecordGetter>(property.Form ?? FormKey.Null);
        return property.Type switch
        {
            ObjectModValueType.WholeNumber => new ObjectModIntProperty<T> { Property = name, FunctionType = Float(property.Function), Value = (uint)property.Value, Value2 = (uint)property.Value2 },
            ObjectModValueType.Number => new ObjectModFloatProperty<T> { Property = name, FunctionType = Float(property.Function), Value = (float)property.Value, Value2 = (float)property.Value2 },
            ObjectModValueType.Bool => new ObjectModBoolProperty<T> { Property = name, FunctionType = Bool(property.Function), Value = property.Value != 0, Value2 = property.Value2 != 0 },
            ObjectModValueType.Enum => new ObjectModEnumProperty<T> { Property = name, FunctionType = EnumFunctionType.Set, EnumIntValue = (uint)property.Value },
            ObjectModValueType.FormInt => new ObjectModFormLinkIntProperty<T> { Property = name, FunctionType = Link(property.Function), Record = form, Value = (uint)property.Value },
            _ => new ObjectModFormLinkFloatProperty<T> { Property = name, FunctionType = Float(property.Function), Record = form, Value = (float)property.Value },
        };
    }

    private static ObjectModFunction Of(FloatFunctionType function) => function switch
    {
        FloatFunctionType.Add => ObjectModFunction.Add,
        FloatFunctionType.MultAndAdd => ObjectModFunction.MultAndAdd,
        _ => ObjectModFunction.Set,
    };

    private static ObjectModFunction Of(BoolFunctionType function) => function switch
    {
        BoolFunctionType.And => ObjectModFunction.And,
        BoolFunctionType.Or => ObjectModFunction.Or,
        _ => ObjectModFunction.Set,
    };

    private static ObjectModFunction Of(FormLinkFunctionType function) => function switch
    {
        FormLinkFunctionType.Add => ObjectModFunction.Add,
        FormLinkFunctionType.Remove => ObjectModFunction.Remove,
        _ => ObjectModFunction.Set,
    };

    private static FloatFunctionType Float(ObjectModFunction function) => function switch
    {
        ObjectModFunction.Add => FloatFunctionType.Add,
        ObjectModFunction.MultAndAdd => FloatFunctionType.MultAndAdd,
        _ => FloatFunctionType.Set,
    };

    private static BoolFunctionType Bool(ObjectModFunction function) => function switch
    {
        ObjectModFunction.And => BoolFunctionType.And,
        ObjectModFunction.Or => BoolFunctionType.Or,
        _ => BoolFunctionType.Set,
    };

    private static FormLinkFunctionType Link(ObjectModFunction function) => function switch
    {
        ObjectModFunction.Add => FormLinkFunctionType.Add,
        ObjectModFunction.Remove => FormLinkFunctionType.Remove,
        _ => FormLinkFunctionType.Set,
    };
}
