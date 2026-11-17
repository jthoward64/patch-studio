// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Inspection;

/// <param name="FormKey">The record.</param>
/// <param name="Layers">Its override chain's plugins in load order, then the project's Edits when shown.</param>
/// <param name="Fields">Its fields across the layers.</param>
public sealed record InspectedRecord(FormKey FormKey, IReadOnlyList<string> Layers, IReadOnlyList<InspectedField> Fields);
