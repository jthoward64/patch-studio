// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>Tags guessed for an item, most specific first, and why.</summary>
/// <param name="Tags">Candidates; the first FIS defines is suggested.</param>
/// <param name="Reason">Why, as shown with the suggestion.</param>
internal sealed record FisGuessHit(IReadOnlyList<string> Tags, string Reason);
