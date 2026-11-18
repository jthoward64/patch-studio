// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records;

/// <summary>The keywords of the costliest effect a record carries, as KID's <c>GetEffectMGEF</c> finds it (ItemData.cpp:43-60).</summary>
/// <param name="resolve">A record's winning version by FormKey; null when the load order lacks it.</param>
public sealed class EffectKeywords(Func<FormKey, IMajorRecordGetter?> resolve)
{
    private static readonly IReadOnlySet<FormKey> None = new HashSet<FormKey>();

    private readonly ConcurrentDictionary<FormKey, IReadOnlySet<FormKey>?> _byHolder = [];
    private readonly ConcurrentDictionary<FormKey, IMagicEffectGetter?> _effects = [];

    /// <returns>Empty when the record carries no effect; null when a record it links to is missing, or for another game.</returns>
    public IReadOnlySet<FormKey>? Of(IMajorRecordGetter record) => record switch
    {
        IIngestibleGetter item => Costliest(item.Effects),
        IIngredientGetter item => Costliest(item.Effects),
        IScrollGetter item => Costliest(item.Effects),
        ISpellGetter item => Costliest(item.Effects),
        IObjectEffectGetter item => Costliest(item.Effects),
        IArmorGetter armor => Through(armor.ObjectEffect.FormKeyNullable),
        IWeaponGetter weapon => Through(weapon.ObjectEffect.FormKeyNullable),
        IBookGetter { Teaches: IBookSpellGetter taught } => Through(taught.Spell.FormKeyNullable),
        ISkyrimMajorRecordGetter => None,
        _ => null,
    };

    // the enchantment or spell another record links to
    private IReadOnlySet<FormKey>? Through(FormKey? holder) =>
        holder is not { IsNull: false } key ? None : _byHolder.GetOrAdd(key, k => resolve(k) is { } record ? Of(record) : null);

    // cost as the game computes it: base cost * (magnitude * duration / 10) ^ 1.1, a duration of 0 counting as 10; the first of equal costs wins
    private IReadOnlySet<FormKey>? Costliest(IReadOnlyList<IEffectGetter> effects)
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
        return costliest is null ? None : costliest.Keywords?.Select(k => k.FormKey).ToHashSet() ?? None;
    }
}
