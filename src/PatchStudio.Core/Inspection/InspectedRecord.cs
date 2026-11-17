// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Inspection;

/// <param name="FormKey">The record.</param>
/// <param name="Plugins">Its override chain, in load order; the last one wins.</param>
/// <param name="Fields">Its fields across the chain.</param>
public sealed record InspectedRecord(FormKey FormKey, IReadOnlyList<ModKey> Plugins, IReadOnlyList<InspectedField> Fields);
