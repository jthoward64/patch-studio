// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Access;

namespace PatchStudio.Core.Games.Fallout4;

internal static class Fallout4Fields
{
    public static readonly FieldTable Table = Build();

    private static FieldTable Build()
    {
        var table = new FieldTable();
        table.Of<IArmorGetter, IArmor>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = v)
            .Whole<int>(RecordField.Value, a => a.Value, (a, v) => a.Value = v)
            .Whole<ushort>(RecordField.ArmorRating, a => a.ArmorRating, (a, v) => a.ArmorRating = v)
            .Kept(RecordField.HeelHeight);
        table.Of<IWeaponGetter, IWeapon>()
            .Add(RecordField.Weight, w => w.Weight, (w, v) => w.Weight = v)
            .Whole<uint>(RecordField.Value, w => w.Value, (w, v) => w.Value = v)
            .Whole<ushort>(RecordField.Damage, w => w.BaseDamage, (w, v) => w.BaseDamage = v)
            .Add(RecordField.Speed, w => w.Speed, (w, v) => w.Speed = v)
            .Add(RecordField.Reach, w => w.Reach, (w, v) => w.Reach = v)
            .Add(RecordField.RangeMin, w => w.MinRange, (w, v) => w.MinRange = v)
            .Add(RecordField.RangeMax, w => w.MaxRange, (w, v) => w.MaxRange = v)
            .Add(RecordField.ActionPointCost, w => w.ActionPointCost, (w, v) => w.ActionPointCost = v)
            .Add(RecordField.CritDamageMult, w => w.CritDamageMult, (w, v) => w.CritDamageMult = v)
            .Add(RecordField.BashDamage, w => w.SecondaryDamage, (w, v) => w.SecondaryDamage = v);
        table.Of<IAmmunitionGetter, IAmmunition>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = v)
            .Whole<uint>(RecordField.Value, a => a.Value, (a, v) => a.Value = v)
            .Add(RecordField.Damage, a => a.Damage, (a, v) => a.Damage = v);
        table.Of<IIngestibleGetter, IIngestible>()
            .Add(RecordField.Weight, i => i.Weight, (i, v) => i.Weight = v)
            .Whole<uint>(RecordField.Value, i => i.Value, (i, v) => i.Value = v);
        table.Of<IBookGetter, IBook>()
            .Add(RecordField.Weight, b => b.Weight, (b, v) => b.Weight = v)
            .Whole<uint>(RecordField.Value, b => b.Value, (b, v) => b.Value = v);
        table.Of<IMiscItemGetter, IMiscItem>()
            .Add(RecordField.Weight, m => m.Weight, (m, v) => m.Weight = v)
            .Whole<int>(RecordField.Value, m => m.Value, (m, v) => m.Value = v);
        table.Of<IKeyGetter, IKey>()
            .Add(RecordField.Weight, k => k.Weight, (k, v) => k.Weight = v)
            .Whole<uint>(RecordField.Value, k => k.Value, (k, v) => k.Value = v);
        table.Of<ILeveledItemGetter, ILeveledItem>()
            .Percent(RecordField.ChanceNone, l => l.ChanceNone, (l, v) => l.ChanceNone = v)
            .Whole<byte>(RecordField.MaxCount, l => l.MaxCount, (l, v) => l.MaxCount = v);
        table.Of<ILeveledNpcGetter, ILeveledNpc>()
            .Percent(RecordField.ChanceNone, l => l.ChanceNone, (l, v) => l.ChanceNone = v)
            .Whole<byte>(RecordField.MaxCount, l => l.MaxCount, (l, v) => l.MaxCount = v);
        table.Of<IProjectileGetter, IProjectile>()
            .Add(RecordField.ProjectileSpeed, p => p.Speed, (p, v) => p.Speed = v)
            .Add(RecordField.ProjectileRange, p => p.Range, (p, v) => p.Range = v)
            .Add(RecordField.Gravity, p => p.Gravity, (p, v) => p.Gravity = v);
        table.Of<ICellGetter, ICell>().Add(RecordField.WaterHeight, c => c.WaterHeight, (c, v) => c.WaterHeight = v);
        // no boolean global: Mutagen cannot read back one it writes
        table.Of<IGlobalFloatGetter, IGlobalFloat>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = v);
        table.Of<IGlobalIntGetter, IGlobalInt>().Whole<int>(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = v);
        table.Of<IGlobalShortGetter, IGlobalShort>().Whole<short>(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = v);
        // none for an NPC whose level follows the player's; setting one fixes it in place of that
        table.Of<INpcGetter, INpc>()
            .Whole<short>(RecordField.Level, n => n.Level is INpcLevelGetter level ? level.Level : null, (n, v) => n.Level = new NpcLevel { Level = v })
            .Add(RecordField.LevelMult, n => n.Level is IPcLevelMultGetter mult ? mult.LevelMult : null, (n, v) => n.Level = new PcLevelMult { LevelMult = v })
            .Whole<short>(RecordField.CalcLevelMin, n => n.CalcMinLevel, (n, v) => n.CalcMinLevel = v)
            .Whole<short>(RecordField.CalcLevelMax, n => n.CalcMaxLevel, (n, v) => n.CalcMaxLevel = v)
            .Whole<short>(RecordField.XpValueOffset, n => n.XpValueOffset, (n, v) => n.XpValueOffset = v);
        PlacedFields.Add(table.Of<IPlacedObjectGetter, IPlacedObject>(), p => p.Position, (p, v) => p.Position = v, p => p.Rotation, (p, v) => p.Rotation = v, p => p.Scale, (p, v) => p.Scale = v);
        PlacedFields.Add(table.Of<IPlacedNpcGetter, IPlacedNpc>(), p => p.Position, (p, v) => p.Position = v, p => p.Rotation, (p, v) => p.Rotation = v, p => p.Scale, (p, v) => p.Scale = v);
        return table;
    }
}
