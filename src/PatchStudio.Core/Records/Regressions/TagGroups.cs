// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Loqui;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>Builds record kinds from Wrye Bash's import groups: which fields of which record types a plugin tagged for a group changes on purpose.</summary>
internal static class TagGroups
{
    /// <summary>The fields of one group on one record type.</summary>
    /// <param name="Tags">The group's tags, any of which a plugin carries to change them.</param>
    /// <param name="Record">The record's Mutagen class.</param>
    /// <param name="Fields">Mutagen's names for the fields.</param>
    /// <param name="Lists">Whether each field is a list whose entries a plugin adds, checked by the set rule.</param>
    public sealed record Entry(IReadOnlyList<string> Tags, Type Record, IReadOnlyList<string> Fields, bool Lists = false);

    /// <summary>The same fields of a group on each of the record types.</summary>
    public static IEnumerable<Entry> Each(string tag, string[] fields, params Type[] records) => records.Select(r => new Entry([tag], r, fields));

    /// <summary>A group's fields on one record type.</summary>
    public static Entry One(string tag, Type record, params string[] fields) => new([tag], record, fields);

    /// <summary>The kinds, one per record type, with every field its entries name; throws on a field the class does not have.</summary>
    /// <param name="partial">Whether a version is a partial form.</param>
    /// <param name="entries">The entries.</param>
    public static IReadOnlyList<RegressionKind> Kinds(Func<IMajorRecordGetter, bool> partial, IEnumerable<Entry> entries) =>
    [
        .. entries.GroupBy(e => e.Record).Select(g =>
        {
            var registration = LoquiRegistration.GetRegister(g.Key);
            List<RegressionField> fields = [];
            foreach (var entry in g)
            {
                foreach (var name in entry.Fields)
                {
                    if (g.Key.GetProperty(name) is null || fields.Any(f => f.Field.Name == name))
                    {
                        throw new ArgumentException($"{g.Key.Name} has no field {name}, or names it twice", nameof(entries));
                    }
                    fields.Add(entry.Lists
                        ? new UnionField(new CopiedField(name)) { Tags = entry.Tags }
                        : new RegressionField(new CopiedField(name), KeepsBlank: true) { Tags = entry.Tags });
                }
            }
            return new RegressionKind(g.Key.Name, registration.ClassType, registration.GetterType, partial, fields);
        }),
    ];
}
