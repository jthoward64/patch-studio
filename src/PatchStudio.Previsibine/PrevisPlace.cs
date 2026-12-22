// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>Where an exterior cell is.</summary>
/// <param name="World">Its worldspace.</param>
/// <param name="X">Its grid column.</param>
/// <param name="Y">Its grid row.</param>
public sealed record PrevisPlace(FormKey World, int X, int Y);
