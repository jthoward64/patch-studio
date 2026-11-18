// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>The list keys a rule line turns flags on and off with.</summary>
/// <param name="Set">The key listing flags turned on.</param>
/// <param name="Remove">The key listing flags turned off.</param>
/// <param name="Names">Each flag's name in those lists.</param>
public sealed record FlagKeys(string Set, string Remove, IReadOnlyDictionary<RecordFlagKind, string> Names);
