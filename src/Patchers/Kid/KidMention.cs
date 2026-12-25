// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kid;

/// <summary>A filter entry KID orders its line's keyword by.</summary>
/// <param name="Keyword">The keyword it names; null for a partial string.</param>
/// <param name="Partial">The partial string, lowercased, which stands for one keyword whose editor ID holds it.</param>
/// <param name="Negated">Whether it is excluded.</param>
/// <param name="Group">The AND group it is in, from 1; 0 for none.</param>
internal sealed record KidMention(KidKeyword? Keyword, string? Partial, bool Negated, int Group);
