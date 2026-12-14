// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Fis.ComplexSorter;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's tags as Traits for each slot, laid out by its categories and written together.</summary>
internal sealed class FisSession : IPatcherSession
{
    private readonly FisConfig _config;
    private readonly FisInstanceNames _names;
    private readonly Lazy<TraitNode> _layout;

    public FisSession(FisConfig config, IModlistContext modlist, ILogger log)
    {
        _config = config;
        _names = new FisInstanceNames(modlist);
        var books = new CsRuleBooks(modlist, b => Loaded(b, log));
        var book = new Lazy<CsRuleBook?>(() => books.Chosen);
        var configuration = new FisConfigurationTrait(book, modlist, new FisWeaponAnimations(modlist));
        var packs = modlist.FilesUnder("Complex Sorter/").Any();
        var chosen = packs ? books.Chosen : null;
        var actions = chosen is null ? [] : CsTraits.For(chosen.Edits, chosen.Targets);
        _layout = new(() => FisLayout.Build(config, packs, actions));
        Recipes =
        [
            new FisRecipe(config, modlist, _names, books, packs ? configuration : null),
            .. chosen?.Plugins.Where(p => !Claimed.Contains(p.Id) && CsRuleBook.Edited(p).Any()).Select(p => new FisPluginRecipe(p, chosen)) ?? [],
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

    // the IDs of Complex Sorter plugins a hand-written Recipe type covers, which get no type of their own
    private static readonly HashSet<string> Claimed = [with(StringComparer.OrdinalIgnoreCase)];

    public IReadOnlyList<ITrait> Traits { get; }

    public IReadOnlyList<IRecipe> Recipes { get; }

    public TraitNode Layout => _layout.Value;

    public IEnumerable<TraitEdit> Expand(IRecordContext record, IReadOnlyList<ITrait> applied)
    {
        var slots = applied.OfType<FisSlotTrait>().ToList();
        return FisNaming.Write(record, _config, _names, slots.LastOrDefault(t => !t.Second), slots.LastOrDefault(t => t.Second));
    }

    private static void Loaded(CsRuleBook? book, ILogger log)
    {
        if (book is { Skipped: > 0 and var skipped })
        {
            log.SkippedRules(skipped);
        }
    }

    private string? Category(string tag) =>
        _config.Categories.Groups.FirstOrDefault(g => g.Tags.Contains(tag))?.Name is { } name ? _config.Names.Text(name) : null;
}
