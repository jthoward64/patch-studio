// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.BodySlide;

/// <summary>What a build did.</summary>
/// <param name="Built">How many outfits it built.</param>
/// <param name="Removed">How many it took out of the mod.</param>
/// <param name="Failed">The outfits BodySlide could not build, each with what it said; what was built of them before is kept.</param>
/// <param name="Kept">Why built outfits could not be put into the mod, or taken out.</param>
public sealed record BuildOutcome(int Built, int Removed, IReadOnlyList<(OutfitBuild Build, string Reason)> Failed, IReadOnlyList<Problem> Kept);
