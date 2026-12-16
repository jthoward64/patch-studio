// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Dsd;

/// <summary>Where DSD keeps a string until it applies it, which decides which strings give way to which (Manager.cpp processEntry).</summary>
internal enum DsdStore
{
    /// <summary>Set on the form once data loads; one per form, type and the line's index.</summary>
    Const,

    /// <summary>Given when the game reads a description or topic; one per form.</summary>
    Runtime1,

    /// <summary>Given when the game reads an NPC's name, a book's description or a prompt, or a response by its number; one per form and index.</summary>
    Runtime2,

    /// <summary>A quest log entry, matched by the quest's stage in game.</summary>
    Legacy,
}

/// <summary>One <c>type</c> DSD reads (Manager.cpp getTranslationType), the record type it names and the Change it makes.</summary>
/// <param name="Name">As written, such as <c>ACTI RNAM</c>.</param>
/// <param name="Store">Where DSD keeps it.</param>
/// <param name="Kind">The kind DSD's const store keys it by, which several types share, such as every <c>FULL</c> but <c>DIAL</c>, <c>NPC_</c> and <c>REFR</c>.</param>
/// <param name="Indexed">Whether DSD's const store keys it by the line's index (MESG ITXT, PERK EPF2, QUST NNAM, PERK EPFD).</param>
/// <param name="RecordType">The record type it names, as <c>IRecordContext.RecordType</c> names it.</param>
/// <param name="Change">The Change a line's string and index make; null when the line does nothing, as one without the index it needs.</param>
/// <param name="Phase">When it applies: 0 as NPCs load, 1 once data loads, 2 as the game shows the text.</param>
internal sealed record DsdType(string Name, DsdStore Store, string Kind, bool Indexed, string RecordType, Func<string, int?, Change?> Change, int Phase);
