// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Globalization;
using System.Reflection;
using Loqui;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Assets;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using Noggog;
using PatchStudio.Contract;

namespace PatchStudio.Core.Inspection;

/// <summary>Reads any record's fields generically, as a tree.</summary>
public static class RecordFields
{
    public static IReadOnlyList<FieldNode> Read(IMajorRecordGetter record) => Fields(record);

    private static List<FieldNode> Fields(ILoquiObject value) => [.. FieldAccessors.For(value).Select(f => Field(f.Name, f.Getter, value))];

    private static FieldNode Field(string name, PropertyInfo getter, object owner) =>
        Untrusted.Run(() => getter.GetValue(owner)).TryGet(out var read, out var error)
            ? Node(name, read)
            : Failed(name, error);

    // Mutagen's getters can throw for data they do not model; the field shows why instead of the record failing
    private static FieldNode Node(string name, object? value) =>
        Untrusted.Run(() => new FieldNode(name, Format(value), Children(value))).TryGet(out var node, out var error) ? node : Failed(name, error);

    private static FieldNode Failed(string name, Problem error) => new(name, null, [], error);

    private static List<FieldNode> Children(object? value) => value switch
    {
        null or string or ITranslatedStringGetter or IFormLinkGetter or IAssetLinkGetter or byte[] or ReadOnlyMemorySlice<byte> => [],
        IMajorRecordGetter => [],
        IEnumerable when Records(value) => [],
        ILoquiObject loqui => Fields(loqui),
        _ when Gendered(value) is { } gendered => [Node("Male", gendered.Male), Node("Female", gendered.Female)],
        IEnumerable entries => Entries([.. entries.Cast<object?>().Select((entry, i) => Node($"[{i}]", entry))]),
        _ => [],
    };

    // a list of simple values, such as keywords, is matched across plugins by value; one of sub-objects by position
    private static List<FieldNode> Entries(List<FieldNode> entries)
    {
        if (entries.Any(e => e.Children.Count > 0 || e.Error is not null))
        {
            return entries;
        }
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        return [.. entries.Select(e =>
        {
            var value = e.Value ?? "";
            var occurrence = seen[value] = seen.GetValueOrDefault(value) + 1;
            return e with { Name = occurrence == 1 ? $"[{value}]" : $"[{value}]#{occurrence}" };
        })];
    }

    private static string? Format(object? value) => value switch
    {
        IMajorRecordGetter record => record.FormKey.ToString(),
        IEnumerable records when Records(value) => records.Cast<object>().Count().ToString(CultureInfo.InvariantCulture),
        null or ILoquiObject => null,
        string text => text,
        ITranslatedStringGetter translated => translated.String,
        IFormLinkGetter link => link.IsNull ? null : link.FormKey.ToString(),
        IAssetLinkGetter asset => asset.GivenPath,
        byte[] bytes => Convert.ToHexString(bytes),
        ReadOnlyMemorySlice<byte> bytes => Convert.ToHexString(bytes),
        IEnumerable => null,
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    // other records held inside this one, such as a cell's references; each is inspected on its own
    private static bool Records(object value) =>
        value.GetType().GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            && i.GetGenericArguments()[0].IsAssignableTo(typeof(IMajorRecordGetter)));

    private sealed record Box(object? Value);

    private static (object? Male, object? Female)? Gendered(object value) =>
        value.GetType().GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IGenderedItemGetter<>)) is { } gendered
            ? (gendered.GetProperty(nameof(IGenderedItemGetter<>.Male))!.GetValue(value), gendered.GetProperty(nameof(IGenderedItemGetter<>.Female))!.GetValue(value))
            : null;
}
