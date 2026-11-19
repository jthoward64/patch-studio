// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

internal static class SkyrimFields
{
    public static readonly FieldTable Table = Build();

    private static FieldTable Build()
    {
        var table = new FieldTable();
        table.Of<IArmorGetter, IArmor>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = (float)v)
            .Add(RecordField.Value, a => a.Value, (a, v) => a.Value = (uint)v)
            .Add(RecordField.ArmorRating, a => a.ArmorRating, (a, v) => a.ArmorRating = (float)v);
        table.Of<IWeaponGetter, IWeapon>()
            .Add(RecordField.Weight, w => w.BasicStats?.Weight, (w, v) => (w.BasicStats ??= new WeaponBasicStats()).Weight = (float)v)
            .Add(RecordField.Value, w => w.BasicStats?.Value, (w, v) => (w.BasicStats ??= new WeaponBasicStats()).Value = (uint)v)
            .Add(RecordField.Damage, w => w.BasicStats?.Damage, (w, v) => (w.BasicStats ??= new WeaponBasicStats()).Damage = (ushort)v)
            .Add(RecordField.Speed, w => w.Data?.Speed, (w, v) => (w.Data ??= new WeaponData()).Speed = (float)v)
            .Add(RecordField.Reach, w => w.Data?.Reach, (w, v) => (w.Data ??= new WeaponData()).Reach = (float)v)
            .Add(RecordField.Stagger, w => w.Data?.Stagger, (w, v) => (w.Data ??= new WeaponData()).Stagger = (float)v)
            .Add(RecordField.RangeMin, w => w.Data?.RangeMin, (w, v) => (w.Data ??= new WeaponData()).RangeMin = (float)v)
            .Add(RecordField.RangeMax, w => w.Data?.RangeMax, (w, v) => (w.Data ??= new WeaponData()).RangeMax = (float)v)
            .Add(RecordField.CritDamage, w => w.Critical?.Damage, (w, v) => (w.Critical ??= new CriticalData()).Damage = (ushort)v)
            .Add(RecordField.CritChanceMult, w => w.Critical?.PercentMult, (w, v) => (w.Critical ??= new CriticalData()).PercentMult = (float)v);
        table.Of<IAmmunitionGetter, IAmmunition>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = (float)v)
            .Add(RecordField.Value, a => a.Value, (a, v) => a.Value = (uint)v)
            .Add(RecordField.Damage, a => a.Damage, (a, v) => a.Damage = (float)v);
        table.Of<IIngestibleGetter, IIngestible>()
            .Add(RecordField.Weight, i => i.Weight, (i, v) => i.Weight = (float)v)
            .Add(RecordField.Value, i => i.Value, (i, v) => i.Value = (uint)v);
        table.Of<IIngredientGetter, IIngredient>()
            .Add(RecordField.Weight, i => i.Weight, (i, v) => i.Weight = (float)v)
            .Add(RecordField.Value, i => i.Value, (i, v) => i.Value = (uint)v);
        table.Of<IBookGetter, IBook>()
            .Add(RecordField.Weight, b => b.Weight, (b, v) => b.Weight = (float)v)
            .Add(RecordField.Value, b => b.Value, (b, v) => b.Value = (uint)v);
        table.Of<IMiscItemGetter, IMiscItem>()
            .Add(RecordField.Weight, m => m.Weight, (m, v) => m.Weight = (float)v)
            .Add(RecordField.Value, m => m.Value, (m, v) => m.Value = (uint)v);
        table.Of<ISoulGemGetter, ISoulGem>()
            .Add(RecordField.Weight, s => s.Weight, (s, v) => s.Weight = (float)v)
            .Add(RecordField.Value, s => s.Value, (s, v) => s.Value = (uint)v);
        table.Of<IKeyGetter, IKey>()
            .Add(RecordField.Weight, k => k.Weight, (k, v) => k.Weight = (float)v)
            .Add(RecordField.Value, k => k.Value, (k, v) => k.Value = (uint)v);
        table.Of<ICellGetter, ICell>().Add(RecordField.WaterHeight, c => c.WaterHeight, (c, v) => c.WaterHeight = (float)v);
        table.Of<IGlobalFloatGetter, IGlobalFloat>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = (float)v);
        table.Of<IGlobalIntGetter, IGlobalInt>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = (int)Math.Round(v));
        table.Of<IGlobalShortGetter, IGlobalShort>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = (short)Math.Round(v));
        table.Of<IGlobalUnknownGetter, IGlobalUnknown>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = (float)v);
        // none for an NPC whose level follows the player's
        table.Of<INpcGetter, INpc>().Add(RecordField.Level, n => n.Configuration.Level is INpcLevelGetter level ? level.Level : null);
        PlacedFields.Add(
            table.Of<IPlacedObjectGetter, IPlacedObject>(),
            p => p.Placement?.Position,
            (p, v) => (p.Placement ??= new Placement()).Position = v,
            p => p.Placement?.Rotation,
            (p, v) => (p.Placement ??= new Placement()).Rotation = v,
            p => p.Scale,
            (p, v) => p.Scale = v);
        PlacedFields.Add(
            table.Of<IPlacedNpcGetter, IPlacedNpc>(),
            p => p.Placement?.Position,
            (p, v) => (p.Placement ??= new Placement()).Position = v,
            p => p.Placement?.Rotation,
            (p, v) => (p.Placement ??= new Placement()).Rotation = v,
            p => p.Scale,
            (p, v) => p.Scale = v);
        return table;
    }
}
