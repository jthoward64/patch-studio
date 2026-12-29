// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>The cells of a load order.</summary>
/// <param name="Places">Each with where its winning record puts it; null for an interior.</param>
/// <param name="Limits">Those with any limits.</param>
internal sealed record LoadedCells(IReadOnlyDictionary<FormKey, PrevisPlace?> Places, IReadOnlyDictionary<FormKey, PrevisLimits> Limits);
