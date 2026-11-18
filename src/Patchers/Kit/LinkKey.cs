// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>The key a rule line sets a link with.</summary>
/// <param name="Key">The key; its value is a form.</param>
/// <param name="Empties">Whether it also takes <c>null</c>, emptying the link.</param>
public sealed record LinkKey(string Key, bool Empties = true);
