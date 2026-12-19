// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Merges;

/// <summary>A record whose merge over its override chain differs from what the winning plugin gives.</summary>
/// <param name="Record">The record.</param>
/// <param name="Kind">Its type, as merged.</param>
/// <param name="Winner">The plugin whose version the load order uses.</param>
/// <param name="Entries">The merged entries, copies of those the plugins give.</param>
/// <param name="Fields">A leveled list's merged fields; null for another type.</param>
/// <param name="Added">The forms the merge gives that the winner does not.</param>
/// <param name="Removed">The forms the winner gives that the merge does not.</param>
internal sealed record MergedRecord(
    FormKey Record, MergeKind Kind, ModKey Winner, IReadOnlyList<object> Entries, ListFields? Fields, IReadOnlyList<FormKey> Added, IReadOnlyList<FormKey> Removed);
