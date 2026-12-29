// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>What a run says beside its files.</summary>
/// <param name="Cells">What each built cell's record gets, in the order given.</param>
/// <param name="Kept">The files of earlier runs that stay as they are, by their data-relative path.</param>
/// <param name="State">What the next run knows the files by.</param>
public sealed record PrevisMade(IReadOnlyList<PrevisCellRecords> Cells, IReadOnlyList<string> Kept, IReadOnlyList<byte> State);
