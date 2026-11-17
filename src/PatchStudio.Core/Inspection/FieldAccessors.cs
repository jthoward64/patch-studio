// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Loqui;

namespace PatchStudio.Core.Inspection;

/// <summary>A Loqui type's fields in declaration order, base type first, as Mutagen's generated masks list them.</summary>
internal static class FieldAccessors
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<(string Name, PropertyInfo Getter)>> Cache = new();

    public static IReadOnlyList<(string Name, PropertyInfo Getter)> For(ILoquiObject value) =>
        Cache.GetOrAdd(value.GetType(), type => Build(type, value.Registration));

    private static IReadOnlyList<(string Name, PropertyInfo Getter)> Build(Type type, ILoquiRegistration registration)
    {
        var levels = new List<Type>();
        for (var mask = registration.MaskType.MakeGenericType(typeof(object)); mask.DeclaringType is not null; mask = mask.BaseType!)
        {
            levels.Insert(0, mask);
        }
        return [.. levels.SelectMany(level => Level(type, level, level == levels[^1] ? registration : null))];
    }

    // the mask names the fields; the declaring class's getter interface orders and reads them
    private static IEnumerable<(string Name, PropertyInfo Getter)> Level(Type type, Type mask, ILoquiRegistration? own)
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var names = mask.GetFields(Declared).Select(f => f.Name).Concat(mask.GetProperties(Declared).Select(p => p.Name)).ToHashSet(StringComparer.Ordinal);
        var getter = Close(type, own?.GetterType) ?? GetterOf(type, mask.DeclaringType!);
        return getter is null
            ? []
            : getter.GetProperties(Declared).Where(p => names.Contains(p.Name) && p.GetIndexParameters().Length == 0).Select(p => (p.Name, p));
    }

    // a generic class's mask sits in an unregistered class of the same name; Mutagen names the getter I<Name>Getter
    private static Type? GetterOf(Type type, Type loquiClass)
    {
        if (LoquiRegistration.TryGetRegister(loquiClass, out var registration) && !registration.GetterType.IsGenericTypeDefinition)
        {
            return registration.GetterType;
        }
        var name = $"I{Unarity(loquiClass.Name)}Getter";
        return type.GetInterfaces().FirstOrDefault(i => i.Namespace == loquiClass.Namespace && Unarity(i.Name) == name);
    }

    // a generic getter interface is closed over the instance's own type arguments
    private static Type? Close(Type type, Type? getter) =>
        getter is { IsGenericTypeDefinition: true }
            ? type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == getter)
            : getter;

    private static string Unarity(string name) => name.IndexOf('`', StringComparison.Ordinal) is var tick and >= 0 ? name[..tick] : name;
}
