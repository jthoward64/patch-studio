// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>
/// The vendor keywords the kind of a Skyrim record calls for, on one its plugin gives none of any mod: by rule, or for a misc item
/// by the item model where it is sure.
/// </summary>
internal static partial class VendorItems
{
    private const string Any = "VendorItem";
    private const double Sure = 0.9;

    public static IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Ammunition", "Book", "Ingestible", "Key", "MiscItem", "Scroll", "SoulGem" };

    /// <summary>What the item model can say of a misc item, as <see cref="ItemModel.Vendor"/> names it.</summary>
    public static IReadOnlyList<string> Learnable { get; } = [
        "VendorItemAnimalHide", "VendorItemAnimalPart", "VendorItemClutter", "VendorItemFateCards", "VendorItemGem", "VendorItemOreIngot", "VendorItemTool",
    ];

    public static IReadOnlyList<string> EditorIds { get; } = [
        "VendorItemArrow", "VendorItemBook", "VendorItemFood", "VendorItemFoodRaw", "VendorItemKey", "VendorItemPoison", "VendorItemPotion", "VendorItemScroll",
        "VendorItemSoulGem", "VendorItemSpellTome", .. Learnable,
    ];

    public static IEnumerable<(string EditorId, string Reason)> For(IRecordContext record, IModlistContext modlist)
    {
        // before any Edit, so that applying one of a tome's two leaves the other suggested
        if (record.Name is not { Length: > 0 } || record.Base.Keywords.Any(k => modlist.KeywordEditorId(k)?.Contains(Any, StringComparison.Ordinal) is true))
        {
            return [];
        }
        return record.Record switch
        {
            IAmmunitionGetter ammunition when !ammunition.Flags.HasFlag(Ammunition.Flag.NonPlayable) && !record.HasKeyword("WeapTypeBoundArrow") => [("VendorItemArrow", Strings.ReasonAmmunition)],
            IBookGetter { Teaches: IBookSpellGetter } => [("VendorItemBook", Strings.ReasonTeachesSpell), ("VendorItemSpellTome", Strings.ReasonTeachesSpell)],
            IIngestibleGetter ingestible => Ingestible(ingestible, record.Name),
            IKeyGetter => [("VendorItemKey", Strings.ReasonKey)],
            IScrollGetter => [("VendorItemScroll", Strings.ReasonScroll)],
            ISoulGemGetter => [("VendorItemSoulGem", Strings.ReasonSoulGem)],
            IMiscItemGetter misc => Learned(misc, record.Base, modlist),
            _ => [],
        };
    }

    private static IEnumerable<(string EditorId, string Reason)> Learned(IMiscItemGetter misc, IRecordContext record, IModlistContext modlist)
    {
        if (modlist.TimesPlaced(misc.FormKey) is not { } placed || modlist.QuestsPointingAt(misc.FormKey) is not { } quests)
        {
            return [];
        }
        var item = new ItemInputs(GameCategory.Skyrim, "MiscItem", record.Name ?? "", record.EditorId, misc.Model?.File.GivenPath, null, [],
            [.. record.Keywords.Select(modlist.KeywordEditorId).OfType<string>()], misc.Value, misc.Weight, placed, quests);
        var (keyword, likelihood) = ItemModel.Shipped.Vendor.Likelihoods(item).MaxBy(l => l.Value);
        return likelihood >= Sure ? [(keyword, Strings.FormatReasonLearned(likelihood.ToString("P0", System.Globalization.CultureInfo.CurrentCulture)))] : [];
    }

    // value 0, weight 0 and no keywords: a mod's menu or control item, whatever its mesh
    private static IEnumerable<(string EditorId, string Reason)> Ingestible(IIngestibleGetter ingestible, string name) =>
        ingestible.Value == 0 && ingestible.Weight == 0 && ingestible.Keywords is not { Count: > 0 } ? []
        : ingestible.Flags.HasFlag(Mutagen.Bethesda.Skyrim.Ingestible.Flag.Poison) ? [("VendorItemPoison", Strings.ReasonPoison)]
        : !ingestible.Flags.HasFlag(Mutagen.Bethesda.Skyrim.Ingestible.Flag.FoodItem) ? [("VendorItemPotion", Strings.ReasonPotion)]
        : Raw().Match(name) is { Success: true } raw ? [("VendorItemFoodRaw", Strings.FormatReasonNameContains(raw.Value))]
        : [("VendorItemFood", Strings.ReasonFood)];

    [GeneratedRegex(@"\b(raw|uncooked)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Raw();
}
