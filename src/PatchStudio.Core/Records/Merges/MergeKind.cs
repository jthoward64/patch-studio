// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using F = Mutagen.Bethesda.Fallout4;
using S = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records.Merges;

/// <summary>A type of record whose entries are merged over its override chain, as a game stores it.</summary>
/// <param name="RecordType">The type's name, such as <c>LeveledItem</c>.</param>
/// <param name="Getter">The type's getter interface.</param>
/// <param name="Entries">A version's entries, copied out of the plugin.</param>
/// <param name="Form">The form an entry gives.</param>
/// <param name="Level">The level an entry needs; null for a type that is not a leveled list.</param>
/// <param name="Fields">A leveled list's own fields; null for a type that is not one.</param>
/// <param name="Carried">The fields a merge carries, by Mutagen's names for them.</param>
/// <param name="Write">Puts merged entries, and a leveled list's merged fields, on a record of the type.</param>
internal sealed record MergeKind(
    string RecordType,
    Type Getter,
    Func<IMajorRecordGetter, IReadOnlyList<object>> Entries,
    Func<object, FormKey> Form,
    Func<object, int>? Level,
    Func<IMajorRecordGetter, ListFields>? Fields,
    IReadOnlyList<string> Carried,
    Action<IMajorRecord, IReadOnlyList<object>, ListFields?> Write)
{
    /// <summary>The types merged for a game; none for a game not read here.</summary>
    public static IReadOnlyList<MergeKind> For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => Skyrim,
        GameCategory.Fallout4 => Fallout4,
        _ => [],
    };

    private static readonly IReadOnlyList<MergeKind> Skyrim =
    [
        new("LeveledItem", typeof(S.ILeveledItemGetter),
            r => Copies(((S.ILeveledItemGetter)r).Entries, e => e.DeepCopy()),
            e => ((S.LeveledItemEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((S.LeveledItemEntry)e).Data?.Level ?? 0,
            r => r is S.ILeveledItemGetter l ? new(l.ChanceNone, null, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r)),
            ["Entries", "ChanceNone", "Global", "Flags"],
            (r, entries, fields) =>
            {
                var list = (S.LeveledItem)r;
                list.Entries = [.. entries.Cast<S.LeveledItemEntry>()];
                (list.ChanceNone, list.Global.FormKeyNullable, list.Flags) = (fields!.ChanceNone ?? Percent.Zero, fields.Global, (S.LeveledItem.Flag)fields.Flags);
            }),
        new("LeveledNpc", typeof(S.ILeveledNpcGetter),
            r => Copies(((S.ILeveledNpcGetter)r).Entries, e => e.DeepCopy()),
            e => ((S.LeveledNpcEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((S.LeveledNpcEntry)e).Data?.Level ?? 0,
            r => r is S.ILeveledNpcGetter l ? new(l.ChanceNone, null, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r)),
            ["Entries", "ChanceNone", "Global", "Flags"],
            (r, entries, fields) =>
            {
                var list = (S.LeveledNpc)r;
                list.Entries = [.. entries.Cast<S.LeveledNpcEntry>()];
                (list.ChanceNone, list.Global.FormKeyNullable, list.Flags) = (fields!.ChanceNone ?? Percent.Zero, fields.Global, (S.LeveledNpc.Flag)fields.Flags);
            }),
        new("LeveledSpell", typeof(S.ILeveledSpellGetter),
            r => Copies(((S.ILeveledSpellGetter)r).Entries, e => e.DeepCopy()),
            e => ((S.LeveledSpellEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((S.LeveledSpellEntry)e).Data?.Level ?? 0,
            r => r is S.ILeveledSpellGetter l ? new(l.ChanceNone, null, null, (uint)l.Flags) : throw new ArgumentException(null, nameof(r)),
            ["Entries", "ChanceNone", "Flags"],
            (r, entries, fields) =>
            {
                var list = (S.LeveledSpell)r;
                list.Entries = [.. entries.Cast<S.LeveledSpellEntry>()];
                (list.ChanceNone, list.Flags) = (fields!.ChanceNone ?? Percent.Zero, (S.LeveledSpell.Flag)fields.Flags);
            }),
        new("Container", typeof(S.IContainerGetter),
            r => Copies(((S.IContainerGetter)r).Items, e => e.DeepCopy()), e => ((S.ContainerEntry)e).Item.Item.FormKey, null, null,
            ["Items"], (r, entries, _) => ((S.Container)r).Items = [.. entries.Cast<S.ContainerEntry>()]),
        new("Npc", typeof(S.INpcGetter),
            r => Copies(((S.INpcGetter)r).Items, e => e.DeepCopy()), e => ((S.ContainerEntry)e).Item.Item.FormKey, null, null,
            ["Items"], (r, entries, _) => ((S.Npc)r).Items = [.. entries.Cast<S.ContainerEntry>()]),
    ];

    private static readonly IReadOnlyList<MergeKind> Fallout4 =
    [
        new("LeveledItem", typeof(F.ILeveledItemGetter),
            r => Copies(((F.ILeveledItemGetter)r).Entries, e => e.DeepCopy()),
            e => ((F.LeveledItemEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((F.LeveledItemEntry)e).Data?.Level ?? 0,
            r => r is F.ILeveledItemGetter l ? new(l.ChanceNone, l.MaxCount, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r)),
            ["Entries", "ChanceNone", "MaxCount", "Global", "Flags"],
            (r, entries, fields) =>
            {
                var list = (F.LeveledItem)r;
                list.Entries = [.. entries.Cast<F.LeveledItemEntry>()];
                (list.ChanceNone, list.MaxCount, list.Global.FormKeyNullable, list.Flags) = (fields!.ChanceNone ?? Percent.Zero, fields.MaxCount ?? 0, fields.Global, (F.LeveledItem.Flag)fields.Flags);
            }),
        new("LeveledNpc", typeof(F.ILeveledNpcGetter),
            r => Copies(((F.ILeveledNpcGetter)r).Entries, e => e.DeepCopy()),
            e => ((F.LeveledNpcEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((F.LeveledNpcEntry)e).Data?.Level ?? 0,
            r => r is F.ILeveledNpcGetter l ? new(l.ChanceNone, l.MaxCount, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r)),
            ["Entries", "ChanceNone", "MaxCount", "Global", "Flags"],
            (r, entries, fields) =>
            {
                var list = (F.LeveledNpc)r;
                list.Entries = [.. entries.Cast<F.LeveledNpcEntry>()];
                (list.ChanceNone, list.MaxCount, list.Global.FormKeyNullable, list.Flags) = (fields!.ChanceNone ?? Percent.Zero, fields.MaxCount ?? 0, fields.Global, (F.LeveledNpc.Flag)fields.Flags);
            }),
        new("Container", typeof(F.IContainerGetter),
            r => Copies(((F.IContainerGetter)r).Items, e => e.DeepCopy()), e => ((F.ContainerEntry)e).Item.Item.FormKey, null, null,
            ["Items"], (r, entries, _) => ((F.Container)r).Items = [.. entries.Cast<F.ContainerEntry>()]),
        new("Npc", typeof(F.INpcGetter),
            r => Copies(((F.INpcGetter)r).Items, e => e.DeepCopy()), e => ((F.ContainerEntry)e).Item.Item.FormKey, null, null,
            ["Items"], (r, entries, _) => ((F.Npc)r).Items = [.. entries.Cast<F.ContainerEntry>()]),
    ];

    private static IReadOnlyList<object> Copies<TGetter>(IReadOnlyList<TGetter>? entries, Func<TGetter, object> copy) => entries is null ? [] : [.. entries.Select(copy)];
}
