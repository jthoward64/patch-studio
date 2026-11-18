// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Records.Mapping;

namespace PatchStudio.Core.Records;

public static class RecordKinds
{
    private static readonly ConcurrentDictionary<GameRelease, Lazy<IReadOnlyList<RecordKind>>> Known = new();

    /// <returns>Every record type a plugin of the game can list, by name, except placed references; worked out once per game.</returns>
    public static IReadOnlyList<RecordKind> For(GameRelease release) => Known.GetOrAdd(release, r => new(() => List(r))).Value;

    private static IReadOnlyList<RecordKind> List(GameRelease release)
    {
        var placed = Placed(release.ToCategory());
        var empty = ModFactory.Activator(ModKey.FromFileName("Empty.esp"), release);
        return
        [
            .. MajorRecordTypeEnumerator.GetMajorRecordTypesFor(release.ToCategory())
                .Where(t => !t.ClassType.IsAbstract && !placed.Any(p => t.GetterType.IsAssignableTo(p)) && Listable(empty, t.GetterType))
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

    // some registered types live only inside other records, and Mutagen cannot list them from a plugin
    private static bool Listable(IModGetter mod, Type getter)
    {
        try
        {
            _ = mod.EnumerateMajorRecords(getter).Any();
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string? Signature(Type recordClass) =>
        recordClass.GetField("GrupRecordType", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is RecordType type
            ? type.Type
            : null;
}
