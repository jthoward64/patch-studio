// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records.Mapping;

namespace PatchStudio.Core.Records;

public static class RecordKinds
{
    /// <returns>Every concrete record type of the game, by name, except placed references.</returns>
    public static IReadOnlyList<RecordKind> For(GameRelease release)
    {
        var placed = Placed(release.ToCategory());
        return
        [
            .. MajorRecordTypeEnumerator.GetMajorRecordTypesFor(release.ToCategory())
                .Where(t => !t.ClassType.IsAbstract && !placed.Any(p => t.GetterType.IsAssignableTo(p)))
                .Select(t => new RecordKind(t.GetterType, t.ClassType.Name, Signature(t.ClassType)))
                .OrderBy(k => k.Name, StringComparer.Ordinal),
        ];
    }

    // placed objects and actors in cells: far more numerous than anything else
    private static Type[] Placed(GameCategory category) => category switch
    {
        GameCategory.Skyrim => [typeof(Mutagen.Bethesda.Skyrim.IPlacedGetter), typeof(Mutagen.Bethesda.Skyrim.IPlacedSimpleGetter)],
        GameCategory.Fallout4 => [typeof(Mutagen.Bethesda.Fallout4.IPlacedGetter), typeof(Mutagen.Bethesda.Fallout4.IPlacedSimpleGetter)],
        _ => throw new NotSupportedException($"Unsupported game: {category}"),
    };

    private static string? Signature(Type recordClass) =>
        recordClass.GetField("GrupRecordType", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is RecordType type
            ? type.Type
            : null;
}
