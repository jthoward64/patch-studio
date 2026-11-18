// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>Writes an item's FIS tags: the applied ones, and the name's own where a slot has none applied.</summary>
internal static class FisNaming
{
    /// <summary>
    /// The name's tags replaced by <c>[first] [second]</c>. An unapplied first slot keeps the name's first tag; an
    /// unapplied second keeps the name's second only while the first is unapplied too.
    /// </summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="config">FIS as installed.</param>
    /// <param name="first">The Trait applied to the first slot.</param>
    /// <param name="second">The Trait applied to the second slot.</param>
    public static IEnumerable<TraitEdit> Write(IRecordContext record, FisConfig config, FisSlotTrait? first, FisSlotTrait? second)
    {
        var owner = (ITrait?)first ?? second;
        if (owner is null || record.Name is not { } name)
        {
            yield break;
        }
        var parsed = config.Parse(name);
        yield return new TraitEdit(owner, new Edit(record.FormKey, new SetName(parsed.Rest)));
        if ((first?.Keyword ?? parsed.First) is { } firstTag)
        {
            yield return new TraitEdit(owner, new Edit(record.FormKey, new AddNameTag(NameTagPosition.Prefix, $"[{firstTag}]")));
        }
        if ((second?.Keyword ?? (first is null ? parsed.Second : null)) is { } secondTag)
        {
            yield return new TraitEdit((ITrait?)second ?? owner, new Edit(record.FormKey, new AddNameTag(NameTagPosition.Prefix, $"[{secondTag}]")));
        }
    }
}
