// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games.Skyrim;

/// <summary>The costliest effect a Skyrim record carries, as KID's <c>GetEffectMGEF</c> finds it (ItemData.cpp:43-60).</summary>
/// <param name="resolve">A record's winning version by FormKey; null when the load order lacks it.</param>
internal sealed class SkyrimEffects(Func<FormKey, IMajorRecordGetter?> resolve) : IRecordEffects
{
    private readonly ConcurrentDictionary<FormKey, CarriedEffect?> _byHolder = [];
    private readonly ConcurrentDictionary<FormKey, IMagicEffectGetter?> _effects = [];

    public CarriedEffect? Of(IMajorRecordGetter record) => record switch
    {
        IIngestibleGetter item => Costliest(item.Effects),
        IIngredientGetter item => Costliest(item.Effects),
        IScrollGetter item => Costliest(item.Effects),
        ISpellGetter item => Costliest(item.Effects),
        IObjectEffectGetter item => Costliest(item.Effects),
        IArmorGetter armor => Through(armor.ObjectEffect.FormKeyNullable),
        IWeaponGetter weapon => Through(weapon.ObjectEffect.FormKeyNullable),
        IBookGetter { Teaches: IBookSpellGetter taught } => Through(taught.Spell.FormKeyNullable),
        _ => CarriedEffect.None,
    };

    // the enchantment or spell another record links to
    private CarriedEffect? Through(FormKey? holder) =>
        holder is not { IsNull: false } key ? CarriedEffect.None : _byHolder.GetOrAdd(key, k => resolve(k) is { } record ? Of(record) : null);

    // cost as the game computes it: base cost * (magnitude * duration / 10) ^ 1.1, a duration of 0 counting as 10; the first of equal costs wins
    private CarriedEffect? Costliest(IReadOnlyList<IEffectGetter> effects)
    {
        IMagicEffectGetter? costliest = null;
        var highest = double.NegativeInfinity;
        foreach (var effect in effects)
        {
            if (effect.BaseEffect.FormKeyNullable is not { IsNull: false } key)
            {
                continue;
            }
            if (_effects.GetOrAdd(key, k => resolve(k) as IMagicEffectGetter) is not { } magicEffect)
            {
                return null;
            }
            var duration = effect.Data?.Duration is null or 0 ? 10 : effect.Data.Duration;
            var cost = magicEffect.BaseCost * Math.Pow((effect.Data?.Magnitude ?? 0) * duration / 10.0, 1.1);
            if (cost > highest)
            {
                (costliest, highest) = (magicEffect, cost);
            }
        }
        return costliest is null ? CarriedEffect.None : new CarriedEffect(costliest.FormKey, costliest.Keywords?.Select(k => k.FormKey).ToHashSet() ?? CarriedEffect.None.Keywords);
    }
}
