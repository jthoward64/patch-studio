// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.VoiceSynth;

/// <summary>What making a layer's voice files did.</summary>
/// <param name="Made">How many files were made.</param>
/// <param name="Nothing">The files xVASynth made nothing for.</param>
/// <param name="Kept">Why files could not be put into the mod, or taken out.</param>
public sealed record SynthOutcome(int Made, IReadOnlyList<string> Nothing, IReadOnlyList<Problem> Kept);
