// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A record of a plugin's masters that the plugin marks deleted.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Record">The record.</param>
/// <param name="RecordType">The record's type's name, such as <c>PlacedObject</c>.</param>
public sealed record DeletedRecord(ModKey Plugin, FormKey Record, string RecordType);
