// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A key of an INI section with where it is.</summary>
/// <param name="Source">Its line.</param>
/// <param name="Key">As written, trailing space trimmed.</param>
/// <param name="Value">Trimmed; null for a key-only line.</param>
public sealed record IniEntry(RuleSource Source, string Key, string? Value);
