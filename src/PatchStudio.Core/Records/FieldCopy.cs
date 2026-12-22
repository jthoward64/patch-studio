// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Loqui;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

/// <summary>A record's top-level fields by Mutagen's names for them: which differ between two versions, and copying some from one to another.</summary>
/// <remarks>Mutagen's per-type equals masks and translation masks are generated types reached through each type's mix-in class.</remarks>
public static class FieldCopy
{
    // a record's identity and its header's bookkeeping, never carried
    private static readonly HashSet<string> Bookkeeping = [with(StringComparer.Ordinal), "FormKey", "VersionControl", "Version2", "FormVersion"];

    private static readonly ConcurrentDictionary<Type, (Type Class, Type MixIn)> Types = new();

    // a crystal is read only once made, so one serves every copy of those fields
    private static readonly ConcurrentDictionary<(Type Class, string Fields), (object Crystal, MethodInfo Copy)> Copies = new();

    /// <summary>The fields where the records differ, by name.</summary>
    public static IReadOnlyList<string> Differing(IMajorRecordGetter first, IMajorRecordGetter second)
    {
        var (_, mixin) = Of(first);
        var method = mixin.GetMethods().First(m => m.Name == "GetEqualsMask" && m.GetParameters().Length == 3);
        var mask = method.Invoke(null, [first, second, Enum.Parse(method.GetParameters()[2].ParameterType, "All")])!;
        var type = mask.GetType();
        return
        [
            .. type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => (f.Name, Value: f.GetValue(mask)))
                .Concat(type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0).Select(p => (p.Name, Value: p.GetValue(mask))))
                .Where(f => !Bookkeeping.Contains(f.Name) && !Same(f.Value))
                .Select(f => f.Name)
                .Distinct(StringComparer.Ordinal),
        ];
    }

    /// <summary>The names of a record class's top-level fields, as <see cref="CopyIn"/> takes them, without its identity and bookkeeping.</summary>
    public static IReadOnlyList<string> Names(Type recordClass) =>
        [.. recordClass.GetNestedType("TranslationMask")!.GetFields().Select(f => f.Name).Where(n => n is not ("DefaultOn" or "OnOverall") && !Bookkeeping.Contains(n))];

    /// <summary>Copies the named fields from the source into the record, leaving its others as they are; a name the type lacks is skipped.</summary>
    public static void CopyIn(IMajorRecord record, IMajorRecordGetter source, IEnumerable<string> fields)
    {
        ArgumentNullException.ThrowIfNull(source);
        var (type, mixin) = Of(source);
        var (crystal, copy) = Copies.GetOrAdd((type, string.Join('\n', fields)), key =>
        {
            var maskType = key.Class.GetNestedType("TranslationMask")!;
            var mask = Activator.CreateInstance(maskType, false, true)!;
            foreach (var name in key.Fields.Split('\n'))
            {
                if (maskType.GetField(name) is not { } field)
                {
                    continue;
                }
                field.SetValue(mask, Whole(field.FieldType));
            }
            return (maskType.GetMethod("GetCrystal")!.Invoke(mask, [])!,
                mixin.GetMethods().First(m => m.Name == "DeepCopyIn" && m.GetParameters() is [_, _, _, { ParameterType.Name: "TranslationCrystal" }]));
        });
        copy.Invoke(null, [record, source, null, crystal]);
    }

    // a mask's value for all of a field: one for men and one for women where a record has both
    private static object Whole(Type mask) =>
        Nullable.GetUnderlyingType(mask) is { } inner ? Whole(inner)
        : mask == typeof(bool) ? true
        : mask.IsGenericType && mask.GetGenericTypeDefinition() == typeof(GenderedItem<>) && mask.GetGenericArguments() is [var part]
            ? Activator.CreateInstance(mask, Whole(part), Whole(part))!
        : Activator.CreateInstance(mask, true, true)!;

    // a mask entry: a bool for a plain field, an item with an overall verdict for one with parts
    private static bool Same(object? value) => value switch
    {
        null => true,
        bool same => same,
        _ => value.GetType().GetField("Overall")?.GetValue(value) is bool overall ? overall : value.GetType().GetProperty("Overall")?.GetValue(value) is not bool all || all,
    };

    private static (Type Class, Type MixIn) Of(IMajorRecordGetter record) => Types.GetOrAdd(record.GetType(), t =>
    {
        var registration = LoquiRegistration.GetRegister(t)!;
        return (registration.ClassType, registration.ClassType.Assembly.GetType($"{registration.Namespace}.{registration.Name}MixIn")!);
    });
}
