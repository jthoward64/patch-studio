// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Puts a form in a list of the record, such as a faction an NPC is in or a spell it has; nothing when it is there already.</summary>
/// <param name="List">Which list.</param>
/// <param name="Form">The form.</param>
/// <param name="Rank">Its rank, for a faction or a perk; ignored elsewhere.</param>
public sealed record AddEntry(RecordList List, FormKey Form, short Rank = 0) : Change;

/// <summary>Takes a form out of a list of the record.</summary>
/// <param name="List">Which list.</param>
/// <param name="Form">The form.</param>
public sealed record RemoveEntry(RecordList List, FormKey Form) : Change;
