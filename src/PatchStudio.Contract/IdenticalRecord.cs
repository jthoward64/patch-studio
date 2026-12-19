// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A record a plugin carries unchanged from one of its masters.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Record">The record.</param>
/// <param name="RecordType">The record's type's name, such as <c>Armor</c>.</param>
/// <param name="Master">The master it matches.</param>
public sealed record IdenticalRecord(ModKey Plugin, FormKey Record, string RecordType, ModKey Master);
