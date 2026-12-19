// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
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
internal sealed record MergeKind(
    string RecordType,
    Type Getter,
    Func<IMajorRecordGetter, IReadOnlyList<object>> Entries,
    Func<object, FormKey> Form,
    Func<object, int>? Level,
    Func<IMajorRecordGetter, ListFields>? Fields)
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
            r => r is S.ILeveledItemGetter l ? new(l.ChanceNone, null, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r))),
        new("LeveledNpc", typeof(S.ILeveledNpcGetter),
            r => Copies(((S.ILeveledNpcGetter)r).Entries, e => e.DeepCopy()),
            e => ((S.LeveledNpcEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((S.LeveledNpcEntry)e).Data?.Level ?? 0,
            r => r is S.ILeveledNpcGetter l ? new(l.ChanceNone, null, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r))),
        new("LeveledSpell", typeof(S.ILeveledSpellGetter),
            r => Copies(((S.ILeveledSpellGetter)r).Entries, e => e.DeepCopy()),
            e => ((S.LeveledSpellEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((S.LeveledSpellEntry)e).Data?.Level ?? 0,
            r => r is S.ILeveledSpellGetter l ? new(l.ChanceNone, null, null, (uint)l.Flags) : throw new ArgumentException(null, nameof(r))),
        new("Container", typeof(S.IContainerGetter),
            r => Copies(((S.IContainerGetter)r).Items, e => e.DeepCopy()), e => ((S.ContainerEntry)e).Item.Item.FormKey, null, null),
        new("Npc", typeof(S.INpcGetter),
            r => Copies(((S.INpcGetter)r).Items, e => e.DeepCopy()), e => ((S.ContainerEntry)e).Item.Item.FormKey, null, null),
    ];

    private static readonly IReadOnlyList<MergeKind> Fallout4 =
    [
        new("LeveledItem", typeof(F.ILeveledItemGetter),
            r => Copies(((F.ILeveledItemGetter)r).Entries, e => e.DeepCopy()),
            e => ((F.LeveledItemEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((F.LeveledItemEntry)e).Data?.Level ?? 0,
            r => r is F.ILeveledItemGetter l ? new(l.ChanceNone, l.MaxCount, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r))),
        new("LeveledNpc", typeof(F.ILeveledNpcGetter),
            r => Copies(((F.ILeveledNpcGetter)r).Entries, e => e.DeepCopy()),
            e => ((F.LeveledNpcEntry)e).Data?.Reference.FormKey ?? FormKey.Null, e => ((F.LeveledNpcEntry)e).Data?.Level ?? 0,
            r => r is F.ILeveledNpcGetter l ? new(l.ChanceNone, l.MaxCount, l.Global.FormKeyNullable, (uint)l.Flags) : throw new ArgumentException(null, nameof(r))),
        new("Container", typeof(F.IContainerGetter),
            r => Copies(((F.IContainerGetter)r).Items, e => e.DeepCopy()), e => ((F.ContainerEntry)e).Item.Item.FormKey, null, null),
        new("Npc", typeof(F.INpcGetter),
            r => Copies(((F.INpcGetter)r).Items, e => e.DeepCopy()), e => ((F.ContainerEntry)e).Item.Item.FormKey, null, null),
    ];

    private static IReadOnlyList<object> Copies<TGetter>(IReadOnlyList<TGetter>? entries, Func<TGetter, object> copy) => entries is null ? [] : [.. entries.Select(copy)];
}
