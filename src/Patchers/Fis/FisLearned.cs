// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>The kind of a food or misc item: a menu item's by rule, any other's from the item model where it is sure.</summary>
internal sealed class FisLearned(ItemSeries series)
{
    private const double Sure = 0.8;
    private const string MenuItem = "Device";

    /// <summary>Every tag it can give.</summary>
    public static IEnumerable<string> Tags => [MenuItem, .. ItemModel.Shipped.Food.Classes, .. ItemModel.Shipped.Misc.Classes];

    public FisGuessHit? For(IRecordContext record, IModlistContext seen) => record.Record switch
    {
        IIngestibleGetter { Value: 0, Weight: 0 } when record.Keywords.Count == 0 => new FisGuessHit([MenuItem], Strings.ReasonMenuItem),
        IIngestibleGetter food => Learned(ItemModel.Shipped.Food,
            Inputs(record, "Ingestible", food.PreviewTransform.FormKeyNullable, [.. food.Effects.Select(e => e.BaseEffect.FormKeyNullable)],
                food.Value, food.Weight, seen, null)),
        IMiscItemGetter { Components: null or { Count: 0 } } misc when !Keywords(record, seen).Contains("ObjectTypeLooseMod") => Learned(ItemModel.Shipped.Misc,
            Inputs(record, "MiscItem", misc.PreviewTransform.FormKeyNullable, [], misc.Value, misc.Weight, seen, series.Of(record))),
        _ => null,
    };

    private static FisGuessHit? Learned(ItemClassifier model, ItemInputs? item) =>
        item is not null && model.Likelihoods(item).MaxBy(l => l.Value) is var (kind, likelihood) && likelihood >= Sure
            ? new FisGuessHit([kind], Strings.FormatReasonLearned(likelihood.ToString("P0", CultureInfo.CurrentCulture)))
            : null;

    private static ItemInputs? Inputs(IRecordContext record, string type, FormKey? preview, IReadOnlyList<FormKey?> effects,
        double value, double weight, IModlistContext seen, IReadOnlyList<int>? series) =>
        seen.TimesPlaced(record.FormKey) is { } placed && seen.QuestsPointingAt(record.FormKey) is { } quests
            ? new ItemInputs(GameCategory.Fallout4, type, record.Name ?? "", record.EditorId, record.Trait(RecordTrait.Model), EditorId(preview, "Transform", seen),
                [.. effects.Select(e => EditorId(e, "MagicEffect", seen))], [.. Keywords(record, seen)], value, weight, placed, quests, series)
            : null;

    private static string? EditorId(FormKey? form, string type, IModlistContext seen) => form is { } key ? seen.Record(key, type)?.EditorId : null;

    private static IEnumerable<string> Keywords(IRecordContext record, IModlistContext seen) => record.Keywords.Select(seen.KeywordEditorId).OfType<string>();
}
