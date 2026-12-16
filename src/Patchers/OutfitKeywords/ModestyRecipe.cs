// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Dynamic Feminine Female Modesty Animations' keywords for what an armor's Advanced Nudity Detection keywords say it covers.</summary>
internal sealed class ModestyRecipe : IRecipe
{
    private readonly Dictionary<FormKey, string> _named;
    private readonly Dictionary<string, string> _traits;
    private readonly List<string> _offered;

    private ModestyRecipe(IReadOnlyDictionary<string, OutfitKeyword> keywords)
    {
        _named = keywords.Values.Where(k => k.Form is not null).ToDictionary(k => k.Form!.Value, k => k.EditorId);
        _offered = [.. ModestyCoverage.Keywords.Where(k => keywords.GetValueOrDefault(k)?.Form is not null)];
        _traits = _offered.ToDictionary(k => k, k => keywords[k].Trait, StringComparer.Ordinal);
    }

    /// <returns>The Recipe; null unless both mods' keywords are loaded.</returns>
    /// <param name="keywords">The catalogue's keywords by editor ID.</param>
    public static ModestyRecipe? For(IReadOnlyDictionary<string, OutfitKeyword> keywords) =>
        new[] { ModestyCoverage.Revealing, ModestyCoverage.Covering, "AND_ArmorTop" }.All(k => keywords.GetValueOrDefault(k)?.Form is not null) ? new(keywords) : null;

    public RecipeInfo Info { get; } = new("modesty", Strings.ModestyName, Strings.ModestyDescription);

    public RecipeType Type { get; } = new("outfit:modesty", Strings.ModestyName, Strings.ModestyDescription);

    public IReadOnlySet<string> RecordTypes => ItemTypes.Armor;

    public IReadOnlySet<string> Traits => _traits.Values.ToHashSet(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (!ask.Running || record.RecordType != "Armor" || record.BipedSlots is not { } slots
            || AnddCoverage.Of(record.Keywords.Select(k => _named.GetValueOrDefault(k)).OfType<string>()) is not { } wanted
            || ModestyCoverage.For(slots, ModestyCoverage.Body.Any(record.Keywords.Contains), wanted, _offered, Held(record)) is not { } given)
        {
            return [];
        }
        var reason = wanted switch
        {
            (true, true) => Strings.ModestyCoversAll,
            (true, false) => Strings.ModestyCoversTop,
            (false, true) => Strings.ModestyCoversBottom,
            _ => Strings.ModestyCoversNothing,
        };
        return [.. given.Select(k => _traits[k]).Where(t => !ask.Dismissed.Contains(t)).Select(t => new Suggestion(t, reason))];
    }

    private HashSet<string> Held(IRecordContext record) =>
        [with(StringComparer.Ordinal), .. record.Keywords.Select(k => _named.GetValueOrDefault(k)).OfType<string>().Where(ModestyCoverage.Keywords.Contains)];
}
