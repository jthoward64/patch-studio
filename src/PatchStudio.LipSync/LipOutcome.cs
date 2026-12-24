// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.LipSync;

/// <summary>What making a layer's lip data did.</summary>
/// <param name="Made">How many voice files got some.</param>
/// <param name="Nothing">The voice files LipGenerator gave none for.</param>
/// <param name="Failed">The voice files LipGenerator failed on, which stay to be made.</param>
/// <param name="Kept">Why files could not be put into the mod, or taken out.</param>
public sealed record LipOutcome(int Made, IReadOnlyList<string> Nothing, IReadOnlyList<string> Failed, IReadOnlyList<Problem> Kept);
