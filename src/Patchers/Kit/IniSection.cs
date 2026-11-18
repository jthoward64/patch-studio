// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>An INI section with its keys in file order, every one kept.</summary>
/// <param name="Name">As first spelled; empty for keys before any header.</param>
/// <param name="Entries">Its keys.</param>
public sealed record IniSection(string Name, IReadOnlyList<IniEntry> Entries);
