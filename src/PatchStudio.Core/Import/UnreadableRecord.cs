// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Import;

/// <summary>A record the plugin overrides that Mutagen cannot read in full, so the import leaves it out.</summary>
/// <param name="Record">The record.</param>
/// <param name="EditorId">Its editor ID; null when it has none.</param>
public sealed record UnreadableRecord(FormKey Record, string? EditorId);
