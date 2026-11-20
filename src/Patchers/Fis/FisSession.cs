// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;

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
        Recipes = [new FisRecipe(config, modlist, _names, log)];
        _layout = new(() => FisLayout.Build(config));
        var paired = FisOverlay.Pairs.Values.SelectMany(p => p.Tags).ToHashSet(StringComparer.Ordinal);
        var tags = config.Tags.All.Select(t => t.Keyword).ToList();
        Traits =
        [
            .. tags.Select(t => new FisSlotTrait(t, false, Category(t), config, _names)),
            .. tags.Where(paired.Contains).Select(t => new FisSlotTrait(t, true, Category(t), config, _names)),
        ];
    }

    public IReadOnlyList<ITrait> Traits { get; }

    public IReadOnlyList<IRecipe> Recipes { get; }

    public TraitNode Layout => _layout.Value;

    public IEnumerable<TraitEdit> Expand(IRecordContext record, IReadOnlyList<ITrait> applied)
    {
        var slots = applied.OfType<FisSlotTrait>().ToList();
        return FisNaming.Write(record, _config, _names, slots.LastOrDefault(t => !t.Second), slots.LastOrDefault(t => t.Second));
    }

    private string? Category(string tag) =>
        _config.Categories.Groups.FirstOrDefault(g => g.Tags.Contains(tag))?.Name is { } name ? _config.Names.Text(name) : null;
}
