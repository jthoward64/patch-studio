// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Access;

namespace PatchStudio.Core.Games.Fallout4;

internal static class Fallout4Flags
{
    public static readonly FlagTable Table = Build();

    private static FlagTable Build()
    {
        var table = new FlagTable();
        table.Of<IPlacedObjectGetter, IPlacedObject>().Add(RecordFlagKind.InitiallyDisabled, FlagTable.StartsDisabled, FlagTable.StartDisabled);
        table.Of<IPlacedNpcGetter, IPlacedNpc>().Add(RecordFlagKind.InitiallyDisabled, FlagTable.StartsDisabled, FlagTable.StartDisabled);
        RecordFlagKind[] leveled = [RecordFlagKind.CalculateFromAllLevels, RecordFlagKind.CalculateForEachItem, RecordFlagKind.UseAll];
        LeveledListFlags.Add(table.Of<ILeveledItemGetter, ILeveledItem>(), l => (int)l.Flags, (l, v) => l.Flags = (LeveledItem.Flag)v, leveled);
        LeveledListFlags.Add(table.Of<ILeveledNpcGetter, ILeveledNpc>(), l => (int)l.Flags, (l, v) => l.Flags = (LeveledNpc.Flag)v, leveled);
        // a flag is a cell's when Mutagen's cell flags name it
        var cells = table.Of<ICellGetter, ICell>();
        foreach (var kind in Enum.GetValues<RecordFlagKind>())
        {
            if (Enum.TryParse<Cell.Flag>(kind.ToString(), out var bit))
            {
                cells.Add(kind, c => c.Flags.HasFlag(bit), (c, on) => c.Flags = on ? c.Flags | bit : c.Flags & ~bit);
            }
        }
        // likewise an NPC's, besides the level that follows the player's, which Mutagen keeps as the level's type
        var npcs = table.Of<INpcGetter, INpc>();
        foreach (var kind in Enum.GetValues<RecordFlagKind>())
        {
            if (Enum.TryParse<Npc.Flag>(kind.ToString(), out var bit))
            {
                npcs.Add(kind, n => n.Flags.HasFlag(bit), (n, on) => n.Flags = on ? n.Flags | bit : n.Flags & ~bit);
            }
        }
        npcs.Add(RecordFlagKind.TemplateTraits, n => n.UseTemplateActors.HasFlag(Npc.TemplateActorType.Traits),
            (n, on) => n.UseTemplateActors = on ? n.UseTemplateActors | Npc.TemplateActorType.Traits : n.UseTemplateActors & ~Npc.TemplateActorType.Traits);
        var effects = table.Of<IMagicEffectGetter, IMagicEffect>();
        foreach (var kind in Enum.GetValues<RecordFlagKind>())
        {
            if (Enum.TryParse<MagicEffect.Flag>(kind.ToString(), out var bit))
            {
                effects.Add(kind, e => e.Flags.HasFlag(bit), (e, on) => e.Flags = on ? e.Flags | bit : e.Flags & ~bit);
            }
        }
        npcs.Add(RecordFlagKind.PcLevelMult, n => n.Level is IPcLevelMultGetter, (n, on) => n.Level = (n.Level, on) switch
        {
            (NpcLevel level, true) => new PcLevelMult { LevelMult = NpcLevelNumber.AsMult(level.Level) },
            (PcLevelMult mult, false) => new NpcLevel { Level = NpcLevelNumber.AsLevel(mult.LevelMult) },
            (var same, _) => same,
        });
        return table;
    }
}
