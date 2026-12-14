// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>The other records of a type built from the same meshes as a record, textures aside, worked out once per catalog of the type.</summary>
/// <param name="records">The modlist's records.</param>
internal sealed class MeshSiblings(RecordResolver records)
{
    private readonly Lock _building = new();
    private readonly Dictionary<string, (RecordCatalog Catalog, Dictionary<FormKey, IReadOnlyList<FormKey>> Siblings)> _byKind = [with(StringComparer.Ordinal)];

    /// <returns>The other records drawn from the record's meshes; none for a record drawn from nothing or of a type without them.</returns>
    /// <param name="recordType">The record's type, as <see cref="Contract.IRecordContext.RecordType"/> names it.</param>
    /// <param name="record">The record.</param>
    public IReadOnlyList<FormKey> Of(string recordType, FormKey record) =>
        records.FindKind(recordType) is { } kind ? Built(kind).GetValueOrDefault(record) ?? [] : [];

    private Dictionary<FormKey, IReadOnlyList<FormKey>> Built(RecordKind kind)
    {
        lock (_building)
        {
            var catalog = records.Catalog(kind);
            if (_byKind.TryGetValue(kind.Name, out var built) && ReferenceEquals(built.Catalog, catalog))
            {
                return built.Siblings;
            }
            var groups = SameMeshes.Keys(records, kind, catalog.Records, textures: false)
                .Where(k => k.Value is not null)
                .GroupBy(k => k.Value, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => g.Select(k => k.Key).ToList());
            Dictionary<FormKey, IReadOnlyList<FormKey>> siblings = [];
            foreach (var group in groups)
            {
                foreach (var key in group)
                {
                    siblings[key] = [.. group.Where(k => k != key)];
                }
            }
            _byKind[kind.Name] = (catalog, siblings);
            return siblings;
        }
    }
}
