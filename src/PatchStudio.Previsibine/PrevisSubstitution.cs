// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>One entry of a material swap.</summary>
/// <param name="From">The material it replaces; a <c>*</c> stands for any text.</param>
/// <param name="To">Its replacement; a <c>*</c> takes the text the next one in <paramref name="From"/> stood for.</param>
/// <param name="Remap">Its colour remapping index.</param>
public sealed record PrevisSubstitution(string From, string To, float? Remap);
