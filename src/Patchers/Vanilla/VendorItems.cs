// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>The vendor keywords the kind of a Skyrim record alone calls for, on one its plugin gives none of any mod.</summary>
internal static class VendorItems
{
    private const string Any = "VendorItem";

    public static IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Ammunition", "Book", "Key", "Scroll", "SoulGem" };

    public static IReadOnlyList<string> EditorIds { get; } = ["VendorItemArrow", "VendorItemBook", "VendorItemKey", "VendorItemScroll", "VendorItemSoulGem", "VendorItemSpellTome"];

    public static IEnumerable<(string EditorId, string Reason)> For(IRecordContext record, Func<FormKey, string?> editorId)
    {
        // before any Edit, so that applying one of a tome's two leaves the other suggested
        if (record.Name is not { Length: > 0 } || record.Base.Keywords.Any(k => editorId(k)?.Contains(Any, StringComparison.Ordinal) is true))
        {
            return [];
        }
        return record.Record switch
        {
            IAmmunitionGetter ammunition when !ammunition.Flags.HasFlag(Ammunition.Flag.NonPlayable) && !record.HasKeyword("WeapTypeBoundArrow") => [("VendorItemArrow", Strings.ReasonAmmunition)],
            IBookGetter { Teaches: IBookSpellGetter } => [("VendorItemBook", Strings.ReasonTeachesSpell), ("VendorItemSpellTome", Strings.ReasonTeachesSpell)],
            IKeyGetter => [("VendorItemKey", Strings.ReasonKey)],
            IScrollGetter => [("VendorItemScroll", Strings.ReasonScroll)],
            ISoulGemGetter => [("VendorItemSoulGem", Strings.ReasonSoulGem)],
            _ => [],
        };
    }
}
