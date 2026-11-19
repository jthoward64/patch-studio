// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Core.Games.Skyrim;

/// <summary>The effects of the records that carry them, read and written.</summary>
internal static class SkyrimEffectLists
{
    public static IReadOnlyList<RecordEffect>? Of(IMajorRecordGetter record) => Getter(record) is { } effects ? [.. effects.Select(Read)] : null;

    public static bool Has(IMajorRecordGetter record) => Getter(record) is not null;

    /// <summary>Gives the record these effects: each of its own kept with its conditions and given the values, added ones without conditions.</summary>
    public static void Set(IMajorRecord record, IReadOnlyList<RecordEffect> effects)
    {
        var list = Setter(record) ?? throw new ArgumentException($"{record.GetType().Name} has no effects", nameof(record));
        var own = list.ToArray();
        list.Clear();
        foreach (var effect in effects)
        {
            var written = effect.Source is { } source ? own[source] : new Effect();
            written.BaseEffect.SetTo(effect.Effect);
            written.Data = new EffectData { Magnitude = effect.Magnitude, Area = effect.Area, Duration = effect.Duration };
            list.Add(written);
        }
    }

    private static RecordEffect Read(IEffectGetter effect, int at) =>
        new(effect.BaseEffect.FormKeyNullable is { IsNull: false } form ? form : null, effect.Data?.Magnitude ?? 0, effect.Data?.Area ?? 0, effect.Data?.Duration ?? 0, at);

    private static IReadOnlyList<IEffectGetter>? Getter(IMajorRecordGetter record) => record switch
    {
        ISpellGetter spell => spell.Effects,
        IScrollGetter scroll => scroll.Effects,
        IObjectEffectGetter enchantment => enchantment.Effects,
        IIngestibleGetter ingestible => ingestible.Effects,
        IIngredientGetter ingredient => ingredient.Effects,
        _ => null,
    };

    private static List<Effect>? Setter(IMajorRecord record) => record switch
    {
        ISpell spell => spell.Effects,
        IScroll scroll => scroll.Effects,
        IObjectEffect enchantment => enchantment.Effects,
        IIngestible ingestible => ingestible.Effects,
        IIngredient ingredient => ingredient.Effects,
        _ => null,
    };
}
