// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

internal static class Fallout4Fields
{
    public static readonly FieldTable Table = Build();

    private static FieldTable Build()
    {
        var table = new FieldTable();
        table.Of<IArmorGetter, IArmor>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = (float)v)
            .Add(RecordField.Value, a => a.Value, (a, v) => a.Value = (int)v)
            .Add(RecordField.ArmorRating, a => a.ArmorRating, (a, v) => a.ArmorRating = (ushort)v);
        table.Of<IWeaponGetter, IWeapon>()
            .Add(RecordField.Weight, w => w.Weight, (w, v) => w.Weight = (float)v)
            .Add(RecordField.Value, w => w.Value, (w, v) => w.Value = (uint)v)
            .Add(RecordField.Damage, w => w.BaseDamage, (w, v) => w.BaseDamage = (ushort)v)
            .Add(RecordField.Speed, w => w.Speed, (w, v) => w.Speed = (float)v)
            .Add(RecordField.Reach, w => w.Reach, (w, v) => w.Reach = (float)v)
            .Add(RecordField.RangeMin, w => w.MinRange, (w, v) => w.MinRange = (float)v)
            .Add(RecordField.RangeMax, w => w.MaxRange, (w, v) => w.MaxRange = (float)v)
            .Add(RecordField.ActionPointCost, w => w.ActionPointCost, (w, v) => w.ActionPointCost = (float)v)
            .Add(RecordField.CritDamageMult, w => w.CritDamageMult, (w, v) => w.CritDamageMult = (float)v)
            .Add(RecordField.BashDamage, w => w.SecondaryDamage, (w, v) => w.SecondaryDamage = (float)v);
        table.Of<IAmmunitionGetter, IAmmunition>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = (float)v)
            .Add(RecordField.Value, a => a.Value, (a, v) => a.Value = (uint)v)
            .Add(RecordField.Damage, a => a.Damage, (a, v) => a.Damage = (float)v);
        table.Of<IIngestibleGetter, IIngestible>()
            .Add(RecordField.Weight, i => i.Weight, (i, v) => i.Weight = (float)v)
            .Add(RecordField.Value, i => i.Value, (i, v) => i.Value = (uint)v);
        table.Of<IBookGetter, IBook>()
            .Add(RecordField.Weight, b => b.Weight, (b, v) => b.Weight = (float)v)
            .Add(RecordField.Value, b => b.Value, (b, v) => b.Value = (uint)v);
        table.Of<IMiscItemGetter, IMiscItem>()
            .Add(RecordField.Weight, m => m.Weight, (m, v) => m.Weight = (float)v)
            .Add(RecordField.Value, m => m.Value, (m, v) => m.Value = (int)v);
        table.Of<IKeyGetter, IKey>()
            .Add(RecordField.Weight, k => k.Weight, (k, v) => k.Weight = (float)v)
            .Add(RecordField.Value, k => k.Value, (k, v) => k.Value = (uint)v);
        table.Of<ICellGetter, ICell>().Add(RecordField.WaterHeight, c => c.WaterHeight, (c, v) => c.WaterHeight = (float)v);
        // no boolean global: Mutagen cannot read back one it writes
        table.Of<IGlobalFloatGetter, IGlobalFloat>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = (float)v);
        table.Of<IGlobalIntGetter, IGlobalInt>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = (int)Math.Round(v));
        table.Of<IGlobalShortGetter, IGlobalShort>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = (short)Math.Round(v));
        PlacedFields.Add(table.Of<IPlacedObjectGetter, IPlacedObject>(), p => p.Position, (p, v) => p.Position = v, p => p.Rotation, (p, v) => p.Rotation = v, p => p.Scale, (p, v) => p.Scale = v);
        PlacedFields.Add(table.Of<IPlacedNpcGetter, IPlacedNpc>(), p => p.Position, (p, v) => p.Position = v, p => p.Rotation, (p, v) => p.Rotation = v, p => p.Scale, (p, v) => p.Scale = v);
        return table;
    }
}
