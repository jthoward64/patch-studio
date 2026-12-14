// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records.Mapping;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Fallout 4's record types by the name the host gives them, with their signatures and the getters a link to them may name.</summary>
internal static class CsRecordTypes
{
    private static readonly IReadOnlyList<(string Name, Type Getter, string Signature)> Known =
    [
        .. MajorRecordTypeEnumerator.GetMajorRecordTypesFor(GameCategory.Fallout4)
            .Where(t => !t.ClassType.IsAbstract)
            .Select(t => (t.ClassType.Name, t.GetterType, Signature(t.ClassType)))
            .Where(t => t.Item3 is not null)
            .Select(t => (t.Name, t.GetterType, t.Item3!)),
    ];

    private static readonly Dictionary<string, string> Signatures = Known.ToDictionary(t => t.Name, t => t.Signature, StringComparer.Ordinal);

    private static readonly ConcurrentDictionary<Type, IReadOnlyList<string>> Targets = new();

    /// <summary>Every signature a record type has.</summary>
    public static IEnumerable<string> All => Signatures.Values.Distinct(StringComparer.Ordinal);

    /// <summary>The signature of a record type, such as <c>ARMO</c> for <c>Armor</c>; null for a type Fallout 4 does not have.</summary>
    public static string? Signature(string recordType) => Signatures.GetValueOrDefault(recordType);

    /// <summary>The names of the record types of a signature, such as each kind of object mod for <c>OMOD</c>.</summary>
    public static IEnumerable<string> Names(string signature) => Known.Where(t => t.Signature == signature).Select(t => t.Name);

    /// <summary>
    /// The record types a link of a getter type may name, such as every item type for a recipe's created object: those whose getter it is, and
    /// those sharing a signature with them, as xEdit checks a link by signature, such as <c>DamageTypeIndexed</c> for <c>DamageType</c>.
    /// </summary>
    public static IReadOnlyList<string> Of(Type getter) =>
        Targets.GetOrAdd(getter, g =>
        {
            var named = Known.Where(t => t.Getter.IsAssignableTo(g)).ToList();
            var signatures = named.Select(t => t.Signature).ToHashSet(StringComparer.Ordinal);
            return [.. named.Concat(Known.Where(t => signatures.Contains(t.Signature))).Select(t => t.Name).Distinct(StringComparer.Ordinal)];
        });

    /// <summary>The signatures of the record types a link of a getter type may name.</summary>
    public static IEnumerable<string> SignaturesOf(Type getter) => Of(getter).Select(n => Signatures[n]).Distinct(StringComparer.Ordinal);

    private static string? Signature(Type recordClass) =>
        recordClass.GetField("GrupRecordType", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) is RecordType type
            ? type.Type
            : null;
}
