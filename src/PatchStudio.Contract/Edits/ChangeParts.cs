// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>The part of a record a change decides, which the last change to it decides alone.</summary>
public static class ChangeParts
{
    /// <returns>A key equal for changes to the same part; null for a change that adds alongside others, such as an item given out.</returns>
    public static (string Kind, object? Key)? Of(Change change) => change switch
    {
        AddKeyword add => ("keyword", add.Keyword),
        RemoveKeyword remove => ("keyword", remove.Keyword),
        SetName or AddNameTag => ("name", null),
        SetField set => ("field", set.Field),
        AddToField add => ("field", add.Field),
        MultiplyField multiply => ("field", multiply.Field),
        SetLink set => ("link", set.Link),
        SetRecordFlag set => ("flag", set.Flag),
        AddEntry add => ("entry", (add.List, add.Form)),
        RemoveEntry remove => ("entry", (remove.List, remove.Form)),
        AddAttachParentSlot add => ("attach", add.Slot),
        RemoveAttachParentSlot remove => ("attach", remove.Slot),
        AddObjectModProperty add => ("property", add.Property),
        RemoveObjectModProperty remove => ("property", remove.Property),
        AddBipedSlot add => ("slot", add.Slot),
        RemoveBipedSlot remove => ("slot", remove.Slot),
        HasTrait has => ("trait", has.Trait),
        NotTrait not => ("trait", not.Trait),
        SuppressSuggestion suppress => ("suggestion", suppress.Trait),
        DistributeItem or AddToFormList or FrameworkAction => null,
        _ => throw new ArgumentOutOfRangeException(nameof(change), change, null),
    };

    /// <summary>Whether the change decides the part <see cref="Of"/> names by this kind and key.</summary>
    public static bool Decides(Change change, string kind, object? key) => Of(change) is { } part && part.Equals((kind, key));
}
