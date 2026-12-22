// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>A condition looked up.</summary>
/// <param name="Text">Its text without its marks.</param>
/// <param name="Negated">Whether it must not hold.</param>
/// <param name="Partial">Whether a keyword whose editor ID contains the text is enough; it names no form then.</param>
/// <param name="Form">The form it names; null for a name no form has.</param>
/// <param name="Type">The form's record type; <c>Other</c> for one the version has no condition for.</param>
internal sealed record BosCondition(string Text, bool Negated, bool Partial, FormKey? Form, string? Type)
{
    /// <summary>Looks a condition up.</summary>
    /// <param name="text">Its text without its marks.</param>
    /// <param name="negated">Whether it must not hold.</param>
    /// <param name="modlist">Finds the form.</param>
    /// <param name="types">The record types the version has conditions for.</param>
    public static BosCondition Of(string text, bool negated, IModlistContext modlist, IReadOnlyList<string> types) =>
        BosReference.Resolve(text, modlist) is { } form
            ? new(text, negated, false, form, TypeOf(form, modlist, types))
            : new(text, negated, false, null, null);

    public static string TypeOf(FormKey form, IModlistContext modlist, IReadOnlyList<string> types) => types.FirstOrDefault(t => modlist.IsRecordType(form, t) == true) ?? "Other";
}

/// <summary>A conditional section's conditions: one of the groups must hold whole, when there are any, and none of the negated others and one
/// of the rest, exact and partial each, when there are any.</summary>
internal sealed record BosFilter(IReadOnlyList<IReadOnlyList<BosCondition>> Groups, IReadOnlyList<BosCondition> Any);

/// <summary>What a line swaps a key to: the one target, one drawn from several, or none, which rejects the line.</summary>
/// <param name="Targets">The targets, in the order BOS draws from.</param>
/// <param name="Undecided">Whether their order, or which of them is the key's, cannot be told.</param>
internal sealed record BosSwap(IReadOnlyList<FormKey> Targets, bool Undecided)
{
    public static BosSwap None { get; } = new([], false);
}

/// <summary>A line as it applies to one of its keys.</summary>
/// <param name="Line">The line.</param>
/// <param name="Swap">What it swaps the key to.</param>
/// <param name="Assigned">Whether its target was drawn for the key when the game loaded, which drops the line's chance.</param>
internal sealed record BosEntry(BosLine Line, BosSwap Swap, bool Assigned = false)
{
    public BosChance Chance => Assigned ? BosChance.Always : Line.Chance!;
}

/// <summary>Lines tried together where their conditions hold, in the order tried.</summary>
internal sealed record BosGroup(BosFilter Filter, IReadOnlyList<BosEntry> Entries);
