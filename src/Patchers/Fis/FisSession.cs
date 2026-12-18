// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Fis.ComplexSorter;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's tags as Traits for each slot, laid out by its categories and written together.</summary>
internal sealed class FisSession : IPatcherSession
{
    private readonly FisConfig _config;
    private readonly FisInstanceNames _names;
    private readonly Lazy<TraitNode> _layout;
    private readonly FisPlacement _placement;

    public FisSession(FisConfig config, IModlistContext modlist, ILogger log)
    {
        _config = config;
        _names = new FisInstanceNames(modlist);
        var books = new CsRuleBooks(modlist, b => Loaded(b, log), log.UnreadFile);
        var book = new Lazy<CsRuleBook?>(() => books.Chosen);
        var configuration = new FisConfigurationTrait(book, modlist, new FisWeaponAnimations(modlist));
        var chosen = books.Chosen;
        var packs = chosen is not null;
        var actions = chosen is null ? [] : CsTraits.For(chosen.Edits.Where(e => !FisEcoRecipe.IsEntryPoint(e.Edit, e.Plugin)), chosen.Targets);
        var placement = new FisPlacement(config);
        _placement = placement;
        _layout = new(() => FisLayout.Build(config, placement, packs, actions));
        Recipes =
        [
            new FisRecipe(config, modlist, _names, books, packs ? configuration : null, new FisLearned(new ItemSeries(modlist))),
            .. chosen is null ? [] : PluginRecipes(chosen, config),
        ];
        var paired = FisOverlay.Pairs.Values.SelectMany(p => p.Tags).ToHashSet(StringComparer.Ordinal);
        var tags = config.Tags.All.Select(t => t.Keyword).ToList();
        Traits =
        [
            .. tags.Select(t => new FisSlotTrait(t, false, Category(t), config, _names)),
            .. tags.Where(paired.Contains).Select(t => new FisSlotTrait(t, true, Category(t), config, _names)),
            .. packs ? [configuration] : Array.Empty<ITrait>(),
            .. actions,
        ];
    }

    public IReadOnlyList<ITrait> Traits { get; }

    public IReadOnlyList<IRecipe> Recipes { get; }

    public TraitNode Layout => _layout.Value;

    public bool ExpandsTogether => true;

    public IEnumerable<TraitEdit> Expand(IRecordContext record, IReadOnlyList<ITrait> applied)
    {
        var slots = applied.OfType<FisSlotTrait>().ToList();
        return FisNaming.Write(record, _config, _names, slots.LastOrDefault(t => !t.Second), slots.LastOrDefault(t => t.Second))
            .Concat(applied.Where(t => t is not FisSlotTrait).SelectMany(t => t.Expand(record).Select(e => new TraitEdit(t, e))));
    }

    // the hand-written types, then a type of its own for each other plugin whose rules change records
    private static IEnumerable<IRecipe> PluginRecipes(CsRuleBook book, FisConfig config) =>
    [
        .. new IRecipe?[] { FisEcoRecipe.For(book), FisMoveRecipesRecipe.For(book), FisAnimationsRecipe.For(book, config) }.OfType<IRecipe>(),
        .. book.Plugins.Where(p => !FisClaim.Claimed.Contains(p.Id) && CsRuleBook.Edited(p).Any()).Select(p => new FisPluginRecipe(p, book)),
    ];

    private static void Loaded(CsRuleBook? book, ILogger log)
    {
        if (book is { Skipped: > 0 and var skipped })
        {
            log.SkippedRules(skipped);
        }
    }

    private string? Category(string tag) => _placement.Category(tag);
}
