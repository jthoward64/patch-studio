// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Access;

namespace PatchStudio.Core.Games.Skyrim;

internal static class SkyrimFields
{
    public static readonly FieldTable Table = Build();

    private static FieldTable Build()
    {
        var table = new FieldTable();
        table.Of<IArmorGetter, IArmor>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = v)
            .Whole<uint>(RecordField.Value, a => a.Value, (a, v) => a.Value = v)
            .Add(RecordField.ArmorRating, a => a.ArmorRating, (a, v) => a.ArmorRating = v);
        table.Of<IWeaponGetter, IWeapon>()
            .Add(RecordField.Weight, w => w.BasicStats?.Weight, (w, v) => (w.BasicStats ??= new WeaponBasicStats()).Weight = v)
            .Whole<uint>(RecordField.Value, w => w.BasicStats?.Value, (w, v) => (w.BasicStats ??= new WeaponBasicStats()).Value = v)
            .Whole<ushort>(RecordField.Damage, w => w.BasicStats?.Damage, (w, v) => (w.BasicStats ??= new WeaponBasicStats()).Damage = v)
            .Add(RecordField.Speed, w => w.Data?.Speed, (w, v) => (w.Data ??= new WeaponData()).Speed = v)
            .Add(RecordField.Reach, w => w.Data?.Reach, (w, v) => (w.Data ??= new WeaponData()).Reach = v)
            .Add(RecordField.Stagger, w => w.Data?.Stagger, (w, v) => (w.Data ??= new WeaponData()).Stagger = v)
            .Add(RecordField.RangeMin, w => w.Data?.RangeMin, (w, v) => (w.Data ??= new WeaponData()).RangeMin = v)
            .Add(RecordField.RangeMax, w => w.Data?.RangeMax, (w, v) => (w.Data ??= new WeaponData()).RangeMax = v)
            .Whole<ushort>(RecordField.CritDamage, w => w.Critical?.Damage, (w, v) => (w.Critical ??= new CriticalData()).Damage = v)
            .Add(RecordField.CritChanceMult, w => w.Critical?.PercentMult, (w, v) => (w.Critical ??= new CriticalData()).PercentMult = v);
        table.Of<IAmmunitionGetter, IAmmunition>()
            .Add(RecordField.Weight, a => a.Weight, (a, v) => a.Weight = v)
            .Whole<uint>(RecordField.Value, a => a.Value, (a, v) => a.Value = v)
            .Add(RecordField.Damage, a => a.Damage, (a, v) => a.Damage = v);
        table.Of<IIngestibleGetter, IIngestible>()
            .Add(RecordField.Weight, i => i.Weight, (i, v) => i.Weight = v)
            .Whole<uint>(RecordField.Value, i => i.Value, (i, v) => i.Value = v);
        table.Of<IIngredientGetter, IIngredient>()
            .Add(RecordField.Weight, i => i.Weight, (i, v) => i.Weight = v)
            .Whole<uint>(RecordField.Value, i => i.Value, (i, v) => i.Value = v);
        // the game holds cost overrides as int32 (SpellItem.h:49, EnchantmentItem.h:37)
        table.Of<ISpellGetter, ISpell>()
            .Whole<int>(RecordField.BaseCost, s => unchecked((int)s.BaseCost), (s, v) => s.BaseCost = unchecked((uint)v))
            .Add(RecordField.ChargeTime, s => s.ChargeTime, (s, v) => s.ChargeTime = v);
        table.Of<IScrollGetter, IScroll>()
            .Add(RecordField.Weight, s => s.Weight, (s, v) => s.Weight = v)
            .Whole<uint>(RecordField.Value, s => s.Value, (s, v) => s.Value = v)
            .Whole<int>(RecordField.BaseCost, s => unchecked((int)s.BaseCost), (s, v) => s.BaseCost = unchecked((uint)v))
            .Add(RecordField.ChargeTime, s => s.ChargeTime, (s, v) => s.ChargeTime = v);
        table.Of<IObjectEffectGetter, IObjectEffect>()
            .Whole<int>(RecordField.BaseCost, e => unchecked((int)e.EnchantmentCost), (e, v) => e.EnchantmentCost = unchecked((uint)v))
            .Whole<int>(RecordField.EnchantmentAmount, e => e.EnchantmentAmount, (e, v) => e.EnchantmentAmount = v)
            .Add(RecordField.ChargeTime, e => e.ChargeTime, (e, v) => e.ChargeTime = v);
        table.Of<IBookGetter, IBook>()
            .Add(RecordField.Weight, b => b.Weight, (b, v) => b.Weight = v)
            .Whole<uint>(RecordField.Value, b => b.Value, (b, v) => b.Value = v);
        table.Of<IMiscItemGetter, IMiscItem>()
            .Add(RecordField.Weight, m => m.Weight, (m, v) => m.Weight = v)
            .Whole<uint>(RecordField.Value, m => m.Value, (m, v) => m.Value = v);
        table.Of<ISoulGemGetter, ISoulGem>()
            .Add(RecordField.Weight, s => s.Weight, (s, v) => s.Weight = v)
            .Whole<uint>(RecordField.Value, s => s.Value, (s, v) => s.Value = v);
        table.Of<IKeyGetter, IKey>()
            .Add(RecordField.Weight, k => k.Weight, (k, v) => k.Weight = v)
            .Whole<uint>(RecordField.Value, k => k.Value, (k, v) => k.Value = v);
        table.Of<ILeveledItemGetter, ILeveledItem>().Percent(RecordField.ChanceNone, l => l.ChanceNone, (l, v) => l.ChanceNone = v);
        table.Of<ILeveledNpcGetter, ILeveledNpc>().Percent(RecordField.ChanceNone, l => l.ChanceNone, (l, v) => l.ChanceNone = v);
        table.Of<ILeveledSpellGetter, ILeveledSpell>().Percent(RecordField.ChanceNone, l => l.ChanceNone, (l, v) => l.ChanceNone = v);
        table.Of<IProjectileGetter, IProjectile>()
            .Add(RecordField.ProjectileSpeed, p => p.Speed, (p, v) => p.Speed = v)
            .Add(RecordField.ProjectileRange, p => p.Range, (p, v) => p.Range = v)
            .Add(RecordField.Gravity, p => p.Gravity, (p, v) => p.Gravity = v);
        table.Of<ICellGetter, ICell>().Add(RecordField.WaterHeight, c => c.WaterHeight, (c, v) => c.WaterHeight = v);
        table.Of<IGlobalFloatGetter, IGlobalFloat>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = v);
        table.Of<IGlobalIntGetter, IGlobalInt>().Whole<int>(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = v);
        table.Of<IGlobalShortGetter, IGlobalShort>().Whole<short>(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = v);
        table.Of<IGlobalUnknownGetter, IGlobalUnknown>().Add(RecordField.GlobalValue, g => g.Data ?? 0, (g, v) => g.Data = v);
        // none for an NPC whose level follows the player's; setting one fixes it in place of that
        table.Of<INpcGetter, INpc>()
            .Add(RecordField.Height, n => n.Height, (n, v) => n.Height = v)
            .Add(RecordField.Weight, n => n.Weight, (n, v) => n.Weight = v)
            .Whole<short>(RecordField.Level, n => n.Configuration.Level is INpcLevelGetter level ? level.Level : null, (n, v) => n.Configuration.Level = new NpcLevel { Level = v })
            .Add(RecordField.LevelMult, n => n.Configuration.Level is IPcLevelMultGetter mult ? mult.LevelMult : null, (n, v) => n.Configuration.Level = new PcLevelMult { LevelMult = v })
            .Whole<short>(RecordField.CalcLevelMin, n => n.Configuration.CalcMinLevel, (n, v) => n.Configuration.CalcMinLevel = v)
            .Whole<short>(RecordField.CalcLevelMax, n => n.Configuration.CalcMaxLevel, (n, v) => n.Configuration.CalcMaxLevel = v);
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
