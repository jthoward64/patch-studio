// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>The key a rule line sets a link with.</summary>
/// <param name="Key">The key; its value is a form.</param>
/// <param name="Empties">Whether it also takes <c>null</c>, emptying the link.</param>
/// <param name="Accepts">The record types a form must be one of, in the order to try them; null for the type the link holds.</param>
public sealed record LinkKey(string Key, bool Empties = true, IReadOnlyList<string>? Accepts = null);
