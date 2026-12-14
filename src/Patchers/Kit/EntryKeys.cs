// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>The keys a rule line puts forms in a list of a record with, and takes them out with.</summary>
/// <param name="ByType">For each record type a form of the list may be, as <see cref="Contract.IRecordContext.RecordType"/> names it, the key
/// adding it and the key removing it, if any.</param>
/// <param name="Ranked">Whether an added form is written with its rank, <c>Plugin|ID=rank</c>.</param>
/// <param name="Rank">The one rank every form is added at, so only an Edit of that rank or of none (0) is written; null when any.</param>
public sealed record EntryKeys(IReadOnlyDictionary<string, (string Add, string? Remove)> ByType, bool Ranked = false, short? Rank = null);
