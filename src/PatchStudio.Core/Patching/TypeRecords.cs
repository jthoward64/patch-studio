// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>The records of each type rules are limited to, each type listed once until <see cref="Forget"/>.</summary>
/// <param name="ofType">The records of a type; null when no rule reaches records by type.</param>
internal sealed class TypeRecords(Func<string, IEnumerable<IRecordContext>>? ofType)
{
    private readonly Dictionary<string, Dictionary<FormKey, (IRecordContext Record, int Index)>> _types = [with(StringComparer.Ordinal)];

    /// <summary>Whether rules limited to types reach records.</summary>
    public bool Typed => ofType is not null;

    /// <summary>The type's records, each with its index in the type's order.</summary>
    public IReadOnlyDictionary<FormKey, (IRecordContext Record, int Index)> Of(string type)
    {
        if (!_types.TryGetValue(type, out var listed))
        {
            listed = [];
            foreach (var record in ofType?.Invoke(type) ?? [])
            {
                listed.TryAdd(record.FormKey, (record, listed.Count));
            }
            _types[type] = listed;
        }
        return listed;
    }

    /// <summary>Lists every type again when next asked, such as once the records the project creates change.</summary>
    public void Forget() => _types.Clear();
}
