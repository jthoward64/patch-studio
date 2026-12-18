// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records.Sets;

namespace PatchStudio.Core.Records.Placement;

/// <summary>What tells an item from others of its type, as words: its name's and editor ID's, its keywords, slots, armor type and animation, and its value and weight in powers of two.</summary>
internal static class ItemTokens
{
    /// <param name="record">The item.</param>
    /// <param name="reader">Reads its game's records.</param>
    /// <param name="keywords">A keyword's editor ID.</param>
    public static IReadOnlyList<string> Of(IMajorRecordGetter record, IRecordReader reader, Func<Mutagen.Bethesda.Plugins.FormKey, string?> keywords)
    {
        List<string> tokens =
        [
            .. Words("n:", reader.Name(record)),
            .. Words("e:", record.EditorID),
            .. (RecordKeywords.Of(record) ?? new HashSet<Mutagen.Bethesda.Plugins.FormKey>()).Select(k => "k:" + (keywords(k) ?? k.ToString()).ToUpperInvariant()),
            .. (BipedSlotMask.Of(record) ?? new HashSet<int>()).Select(s => "s:" + s.ToString(CultureInfo.InvariantCulture)),
        ];
        if (reader.Trait(record, RecordTrait.ArmorType) is { } armor)
        {
            tokens.Add("a:" + armor.ToUpperInvariant());
        }
        if (reader.Trait(record, RecordTrait.WeaponAnimation) is { } animation)
        {
            tokens.Add("t:" + animation.ToUpperInvariant());
        }
        foreach (var (prefix, field) in new[] { ("v:", RecordField.Value), ("w:", RecordField.Weight) })
        {
            if (reader.Get(record, field) is { } value and >= 0)
            {
                tokens.Add(prefix + Math.Round(Math.Log2(value + 1)).ToString(CultureInfo.InvariantCulture));
            }
        }
        return tokens;
    }

    private static IEnumerable<string> Words(string prefix, string? text) => SetWords.Words(text).Where(w => !w.All(char.IsDigit)).Select(w => prefix + w);
}
